using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using System.Xml;
using ClosedXML.Excel;
using DemoMVC.Data;
using DemoMVC.Models;
using DemoMVC.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DemoMVC.Services;

public sealed class ExcelImportException(string message) : Exception(message)
{
}

public sealed record ExcelImportSummary(
    int Inserted,
    int Updated,
    IReadOnlyList<string> TableSummaries);

public sealed class ExcelImportService(AppDbContext context)
{
    private const int MaximumRowsPerSheet = 50_000;
    private const int MaximumErrors = 100;
    public const long MaximumFileSize = 10 * 1024 * 1024;
    public const long MaximumRequestSize = MaximumFileSize + 64 * 1024;

    private static readonly IReadOnlyList<IExcelTableDescriptor> Tables =
    [
        CreateTable<Khoa>("Khoas", nameof(Khoa.MaKhoa), nameof(Khoa.TenKhoa)),
        CreateTable<SanPham>("SanPhams", nameof(SanPham.Id), nameof(SanPham.TenSanPham), nameof(SanPham.Gia), nameof(SanPham.SoLuong)),
        CreateTable<SinhVien>("SinhViens", nameof(SinhVien.MaSinhVien), nameof(SinhVien.HoTen), nameof(SinhVien.NamNhapHoc), nameof(SinhVien.MaHeDaoTao), nameof(SinhVien.MaNganh), nameof(SinhVien.MaKhoa)),
        CreateTable<SinhVienCodeSequence>(
            "SinhVienCodeSequences",
            nameof(SinhVienCodeSequence.NamNhapHoc),
            nameof(SinhVienCodeSequence.MaHeDaoTao),
            nameof(SinhVienCodeSequence.MaNganh),
            nameof(SinhVienCodeSequence.SoThuTuCuoi))
    ];

    public static long MaxFileSize => MaximumFileSize;

    public byte[] CreateTemplate()
    {
        using var workbook = new XLWorkbook();
        foreach (var table in Tables)
        {
            var worksheet = workbook.Worksheets.Add(table.SheetName);
            for (var index = 0; index < table.Columns.Count; index++)
            {
                worksheet.Cell(1, index + 1).Value = table.Columns[index];
                worksheet.Cell(1, index + 1).Style.Font.Bold = true;
            }

            worksheet.SheetView.FreezeRows(1);
            worksheet.Columns().AdjustToContents();
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<ExcelImportSummary> ImportAsync(
        Stream file,
        long fileLength,
        ExcelImportMode mode,
        CancellationToken cancellationToken = default)
    {
        if (fileLength <= 0 || fileLength > MaximumFileSize)
            throw new ExcelImportException("Dung lượng file phải lớn hơn 0 và không vượt quá 10 MB.");

        using var workbook = OpenWorkbook(file);
        var knownSheets = Tables.ToDictionary(
            table => table.SheetName,
            StringComparer.OrdinalIgnoreCase);
        var suppliedWorksheets = workbook.Worksheets.ToList();
        if (suppliedWorksheets.Count == 0)
            throw new ExcelImportException("Workbook không có worksheet dữ liệu.");

        var unknownSheets = suppliedWorksheets
            .Where(sheet => !knownSheets.ContainsKey(sheet.Name))
            .Select(sheet => sheet.Name)
            .ToList();
        if (unknownSheets.Count > 0)
        {
            throw new ExcelImportException(
                $"Workbook chứa worksheet không được hỗ trợ: {string.Join(", ", unknownSheets)}. Chỉ nhập được các bảng ứng dụng trong file mẫu; dữ liệu Identity bị từ chối.");
        }

        var staged = new List<(IExcelTableDescriptor Table, IReadOnlyList<object> Rows)>();
        var errors = new List<string>();
        foreach (var table in Tables)
        {
            var worksheet = suppliedWorksheets.FirstOrDefault(sheet =>
                string.Equals(sheet.Name, table.SheetName, StringComparison.OrdinalIgnoreCase));
            if (worksheet is null)
                continue;

            try
            {
                var rows = table.Parse(worksheet, context, MaximumRowsPerSheet);
                staged.Add((table, rows));
            }
            catch (ExcelImportException exception)
            {
                errors.Add(exception.Message);
                if (errors.Count >= MaximumErrors)
                    break;
            }
        }

        if (errors.Count > 0)
        {
            throw new ExcelImportException(
                string.Join(Environment.NewLine, errors)
                + (errors.Count == MaximumErrors ? $"{Environment.NewLine}Đã dừng báo lỗi sau {MaximumErrors} lỗi đầu tiên." : string.Empty));
        }

        if (staged.Count == 0 || staged.All(item => item.Rows.Count == 0))
            throw new ExcelImportException("Không tìm thấy dòng dữ liệu nào trong workbook.");

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var inserted = 0;
        var updated = 0;
        var tableSummaries = new List<string>();

        foreach (var (table, rows) in staged)
        {
            var result = await table.ApplyAsync(context, rows, mode, cancellationToken);
            inserted += result.Inserted;
            updated += result.Updated;
            tableSummaries.Add($"{table.SheetName}: thêm {result.Inserted}, cập nhật {result.Updated}");
            await context.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return new ExcelImportSummary(inserted, updated, tableSummaries);
    }

    private static XLWorkbook OpenWorkbook(Stream file)
    {
        try
        {
            return new XLWorkbook(file);
        }
        catch (Exception exception) when (
            exception is IOException
            or ArgumentException
            or XmlException)
        {
            throw new ExcelImportException("File không phải workbook Excel .xlsx hợp lệ.");
        }
    }

    private static IExcelTableDescriptor CreateTable<T>(string sheetName, params string[] columns)
        where T : class, new() =>
        new ExcelTableDescriptor<T>(sheetName, columns);

    private interface IExcelTableDescriptor
    {
        string SheetName { get; }
        IReadOnlyList<string> Columns { get; }
        IReadOnlyList<object> Parse(IXLWorksheet worksheet, AppDbContext db, int maximumRows);
        Task<(int Inserted, int Updated)> ApplyAsync(
            AppDbContext db,
            IReadOnlyList<object> rows,
            ExcelImportMode mode,
            CancellationToken cancellationToken);
    }

    private sealed class ExcelTableDescriptor<T>(string sheetName, IReadOnlyList<string> columns)
        : IExcelTableDescriptor
        where T : class, new()
    {
        private readonly Dictionary<string, PropertyInfo> _properties = columns.ToDictionary(
            column => column,
            column => typeof(T).GetProperty(column)
                ?? throw new InvalidOperationException($"Không tìm thấy thuộc tính {typeof(T).Name}.{column}."),
            StringComparer.OrdinalIgnoreCase);

        public string SheetName { get; } = sheetName;
        public IReadOnlyList<string> Columns { get; } = columns;

        public IReadOnlyList<object> Parse(IXLWorksheet worksheet, AppDbContext db, int maximumRows)
        {
            var headerRow = worksheet.Row(1);
            var lastCell = headerRow.LastCellUsed();
            if (lastCell is null)
                throw new ExcelImportException($"Sheet {SheetName}: dòng đầu tiên phải chứa tiêu đề cột.");

            var columnsByIndex = new Dictionary<int, PropertyInfo>();
            var foundColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var errors = new List<string>();

            for (var columnIndex = 1; columnIndex <= lastCell.Address.ColumnNumber; columnIndex++)
            {
                var header = headerRow.Cell(columnIndex).GetString().Trim();
                if (header.Length == 0)
                {
                    errors.Add($"Sheet {SheetName}, ô tiêu đề {columnIndex}: không được để trống.");
                    continue;
                }

                if (!_properties.TryGetValue(header, out var property))
                {
                    errors.Add($"Sheet {SheetName}: cột “{header}” không được hỗ trợ.");
                    continue;
                }

                if (!foundColumns.Add(property.Name))
                {
                    errors.Add($"Sheet {SheetName}: cột “{property.Name}” bị lặp.");
                    continue;
                }

                columnsByIndex[columnIndex] = property;
            }

            foreach (var column in Columns)
            {
                if (typeof(T) == typeof(SanPham)
                    && column == nameof(SanPham.Id))
                    continue;
                if (!foundColumns.Contains(column))
                    errors.Add($"Sheet {SheetName}: thiếu cột bắt buộc “{column}”.");
            }

            if (errors.Count > 0)
                throw new ExcelImportException(string.Join(Environment.NewLine, errors));

            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;
            if (lastRow - 1 > maximumRows)
                throw new ExcelImportException($"Sheet {SheetName}: vượt quá giới hạn {maximumRows:N0} dòng.");

            var key = db.Model.FindEntityType(typeof(T))?.FindPrimaryKey()
                ?? throw new InvalidOperationException($"Entity {typeof(T).Name} chưa cấu hình primary key.");
            var keyProperties = key.Properties
                .Select(property => property.PropertyInfo
                    ?? throw new InvalidOperationException($"Primary key {property.Name} không có CLR property."))
                .ToArray();
            var generatedKeyProperty = key.Properties
                .FirstOrDefault(property => property.ValueGenerated == ValueGenerated.OnAdd)
                ?.PropertyInfo;
            var rows = new List<T>();
            var seenKeys = new HashSet<string>(StringComparer.Ordinal);

            for (var rowNumber = 2; rowNumber <= lastRow; rowNumber++)
            {
                var row = worksheet.Row(rowNumber);
                if (row.CellsUsed().All(cell => cell.IsEmpty()))
                    continue;

                var item = new T();
                foreach (var (columnIndex, property) in columnsByIndex)
                {
                    var cell = row.Cell(columnIndex);
                    try
                    {
                        property.SetValue(item, ConvertCell(cell, property.PropertyType));
                    }
                    catch (FormatException)
                    {
                        errors.Add($"Sheet {SheetName}, dòng {rowNumber}, cột “{property.Name}”: giá trị không hợp lệ.");
                    }
                    catch (OverflowException)
                    {
                        errors.Add($"Sheet {SheetName}, dòng {rowNumber}, cột “{property.Name}”: giá trị vượt giới hạn.");
                    }
                }

                if (errors.Count >= MaximumErrors)
                    break;

                var keyValues = keyProperties.Select(property => property.GetValue(item)).ToArray();
                var hasGeneratedDefaultKey = generatedKeyProperty is not null
                    && IsDefaultValue(generatedKeyProperty.GetValue(item), generatedKeyProperty.PropertyType);
                if (!hasGeneratedDefaultKey
                    && keyProperties.Select((property, index) =>
                        IsDefaultValue(keyValues[index], property.PropertyType)).Any(isDefault => isDefault))
                {
                    errors.Add($"Sheet {SheetName}, dòng {rowNumber}: thiếu giá trị khóa chính.");
                    continue;
                }

                if (!hasGeneratedDefaultKey)
                {
                    var keySignature = string.Join(
                        "\u001f",
                        keyValues.Select(value => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty));
                    if (!seenKeys.Add(keySignature))
                    {
                        errors.Add($"Sheet {SheetName}, dòng {rowNumber}: khóa chính bị trùng trong file.");
                        continue;
                    }
                }

                var validationResults = new List<ValidationResult>();
                if (!Validator.TryValidateObject(
                        item,
                        new ValidationContext(item),
                        validationResults,
                        validateAllProperties: true))
                {
                    foreach (var validationResult in validationResults)
                    {
                        errors.Add(
                            $"Sheet {SheetName}, dòng {rowNumber}: {validationResult.ErrorMessage}");
                    }
                    continue;
                }

                rows.Add(item);
            }

            if (errors.Count > 0)
            {
                throw new ExcelImportException(
                    string.Join(Environment.NewLine, errors.Take(MaximumErrors))
                    + (errors.Count >= MaximumErrors ? $"{Environment.NewLine}Đã dừng báo lỗi sau {MaximumErrors} lỗi đầu tiên." : string.Empty));
            }

            return rows.Cast<object>().ToList();
        }

        public async Task<(int Inserted, int Updated)> ApplyAsync(
            AppDbContext db,
            IReadOnlyList<object> rows,
            ExcelImportMode mode,
            CancellationToken cancellationToken)
        {
            var set = db.Set<T>();
            var key = db.Model.FindEntityType(typeof(T))!.FindPrimaryKey()!;
            var keyProperties = key.Properties
                .Select(property => property.PropertyInfo!)
                .ToArray();
            var generatedKeyProperty = key.Properties
                .FirstOrDefault(property => property.ValueGenerated == ValueGenerated.OnAdd)
                ?.PropertyInfo;
            var inserted = 0;
            var updated = 0;

            foreach (var rowObject in rows)
            {
                var imported = (T)rowObject;
                var keyValues = keyProperties.Select(property => property.GetValue(imported)).ToArray();
                var hasGeneratedDefaultKey = generatedKeyProperty is not null
                    && IsDefaultValue(generatedKeyProperty.GetValue(imported), generatedKeyProperty.PropertyType);
                var existing = hasGeneratedDefaultKey
                    ? null
                    : await set.FindAsync(keyValues, cancellationToken);

                if (existing is not null)
                {
                    if (mode == ExcelImportMode.Append)
                    {
                        var formattedKey = string.Join(", ", keyProperties.Select(property =>
                            $"{property.Name}={property.GetValue(imported)}"));
                        throw new ExcelImportException(
                            $"Sheet {SheetName}: bản ghi có khóa {formattedKey} đã tồn tại. Chọn ghi đè nếu muốn cập nhật.");
                    }

                    db.Entry(existing).CurrentValues.SetValues(imported);
                    updated++;
                    continue;
                }

                if (generatedKeyProperty is not null)
                    generatedKeyProperty.SetValue(imported, GetDefaultValue(generatedKeyProperty.PropertyType));

                await set.AddAsync(imported, cancellationToken);
                inserted++;
            }

            return (inserted, updated);
        }

        private static object? ConvertCell(IXLCell cell, Type destinationType)
        {
            var nullableType = Nullable.GetUnderlyingType(destinationType);
            var targetType = nullableType ?? destinationType;
            if (cell.IsEmpty())
                return nullableType is not null ? null : GetDefaultValue(targetType);

            var text = cell.GetFormattedString(CultureInfo.InvariantCulture).Trim();
            if (targetType == typeof(string))
                return text;
            if (text.Length == 0 && nullableType is not null)
                return null;
            if (targetType.IsEnum)
                return Enum.Parse(targetType, text, ignoreCase: true);
            if (targetType == typeof(int))
            {
                if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer))
                    return integer;
                if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var decimalValue)
                    && decimalValue == decimal.Truncate(decimalValue))
                    return decimal.ToInt32(decimalValue);
                throw new FormatException();
            }

            if (targetType == typeof(decimal)
                && decimal.TryParse(text, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out var number))
                return number;
            if (targetType == typeof(double)
                && double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var doubleValue))
                return doubleValue;
            if (targetType == typeof(bool)
                && bool.TryParse(text, out var boolValue))
                return boolValue;
            return Convert.ChangeType(text, targetType, CultureInfo.InvariantCulture);
        }

        private static bool IsDefaultValue(object? value, Type type) =>
            value is null || Equals(value, GetDefaultValue(type));

        private static object? GetDefaultValue(Type type) =>
            type.IsValueType ? Activator.CreateInstance(type) : null;
    }
}
