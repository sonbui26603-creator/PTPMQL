$(function () {
    const $modal = $("#product-modal");
    const modal = bootstrap.Modal.getOrCreateInstance($modal[0]);
    const $modalTitle = $("#product-modal-title");
    const $modalBody = $("#product-modal-body");
    const $message = $("#product-message");

    function showMessage(text, isError) {
        $message
            .toggleClass("alert-danger", isError)
            .toggleClass("alert-success", !isError)
            .text(text)
            .removeClass("d-none");
    }

    function loadProductTable(searchTerm, page) {
        const $table = $("#product-table").attr("aria-busy", "true");
        return $.get($table.attr("data-product-list-url"), { q: searchTerm, page: page })
            .done(function (html) {
                $table.html(html);
            })
            .fail(function () {
                showMessage("Không tải được danh sách sản phẩm. Vui lòng thử lại.", true);
            })
            .always(function () {
                $table.removeAttr("aria-busy");
            });
    }

    function refreshProductTable() {
        const $list = $("#product-table [data-list-page-index]");
        const searchTerm = $("#product-search").val() || "";
        const page = Number($list.attr("data-list-page-index")) || 1;
        return loadProductTable(searchTerm, page);
    }

    $(document).on("submit", "[data-product-search-form]", function (event) {
        event.preventDefault();
        loadProductTable($(this).find("[name='q']").val(), 1);
    });

    $(document).on("click", "[data-product-search-clear]", function (event) {
        event.preventDefault();
        loadProductTable("", 1);
    });

    $(document).on("click", "[data-product-page]", function (event) {
        event.preventDefault();
        if ($(this).parent().hasClass("disabled")) {
            return;
        }

        loadProductTable(
            $("#product-search").val() || "",
            Number($(this).attr("data-product-page"))
        );
    });

    $(document).on("click", "[data-product-modal-url]", function () {
        const $button = $(this);
        $modalTitle.text($button.attr("data-product-modal-title"));
        $modalBody.html('<div class="text-center py-4" role="status">Đang tải...</div>');
        modal.show();

        $.get($button.attr("data-product-modal-url"))
            .done(function (html) {
                $modalBody.html(html);
                $.validator.unobtrusive.parse($modalBody);
            })
            .fail(function (xhr) {
                $modalBody.empty().append(
                    $("<div>", {
                        class: "alert alert-danger",
                        role: "alert",
                        text: xhr.status === 404
                            ? "Không tìm thấy sản phẩm."
                            : "Không tải được nội dung. Vui lòng thử lại."
                    })
                );
            });
    });

    $(document).on("submit", "[data-product-ajax-form]", function (event) {
        event.preventDefault();

        const form = this;
        const $form = $(form);
        if (!$form.valid()) {
            return;
        }

        const $submit = $form.find(":submit").prop("disabled", true);

        $.ajax({
            url: form.action,
            method: form.method,
            data: new FormData(form),
            processData: false,
            contentType: false,
            dataType: "html"
        })
            .done(function () {
                modal.hide();
                showMessage($form.attr("data-success-message"), false);
                refreshProductTable();
            })
            .fail(function (xhr) {
                if (xhr.status === 422) {
                    $modalBody.html(xhr.responseText);
                    $.validator.unobtrusive.parse($modalBody);
                    return;
                }

                const errorText = xhr.status === 404
                    ? "Không tìm thấy sản phẩm."
                    : xhr.status === 400
                        ? "Yêu cầu không hợp lệ hoặc đã hết hạn. Hãy mở lại hộp thoại rồi thử lại."
                        : "Không thể lưu thay đổi. Vui lòng thử lại.";

                $modalBody.prepend(
                    $("<div>", {
                        class: "alert alert-danger",
                        role: "alert",
                        text: errorText
                    })
                );
            })
            .always(function () {
                $submit.prop("disabled", false);
            });
    });
});
