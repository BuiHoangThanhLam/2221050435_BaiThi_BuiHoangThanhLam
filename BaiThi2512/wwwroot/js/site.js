(() => {
    const modalElement = document.getElementById('crudModal');
    const modalContent = document.getElementById('modalContent');
    const modal = modalElement ? bootstrap.Modal.getOrCreateInstance(modalElement) : null;

    function showMessage(message, isError = false) {
        $('.ajax-message').remove();
        const alert = $('<div>', {
            class: `alert ${isError ? 'alert-danger' : 'alert-success'} alert-dismissible fade show ajax-message`,
            role: 'alert'
        }).text(message);
        alert.append('<button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Đóng"></button>');
        $('main').prepend(alert);
    }

    function loadTable($container, pageIndex = 1) {
        const $filter = $('.filter-form').first();
        const parameters = $filter.length ? $filter.serialize() : '';
        const separator = $container.data('url').includes('?') ? '&' : '?';
        const url = `${$container.data('url')}${separator}${parameters}${parameters ? '&' : ''}pageIndex=${pageIndex}&pageSize=10`;
        $container.addClass('is-loading');
        $.get(url)
            .done(html => $container.html(html))
            .fail(() => showMessage('Không thể tải dữ liệu. Vui lòng thử lại.', true))
            .always(() => $container.removeClass('is-loading'));
    }

    function reloadAllTables(pageIndex = 1) {
        $('[data-table-target]').each(function () {
            loadTable($(this), pageIndex);
        });
    }

    window.humgCrud = {
        initTable: () => reloadAllTables(1)
    };

    function loadModal(url) {
        $.get(url)
            .done(html => {
                $(modalContent).html(html);
                modal?.show();
            })
            .fail(() => showMessage('Không thể mở biểu mẫu. Vui lòng thử lại.', true));
    }

    $(document).on('click', '[data-modal-url]', function () {
        loadModal($(this).data('modal-url'));
    });

    $(document).on('change', '.standard-rule-selector', function () {
        const programId = $(this).data('program-id');
        loadModal(`/Majors/Form?id=${programId}&ruleId=${$(this).val()}`);
    });

    $(document).on('submit', '[data-ajax-form]', function (event) {
        event.preventDefault();
        const form = this;
        $.ajax({
            url: form.action,
            method: form.method,
            data: $(form).serialize(),
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        }).done(result => {
            if (result.success) {
                modal?.hide();
                showMessage(result.message);
                reloadAllTables();
            } else {
                showMessage(result.message || 'Dữ liệu chưa hợp lệ.', true);
            }
        }).fail(xhr => {
            const message = xhr.responseJSON?.message || 'Không thể lưu dữ liệu. Vui lòng tải lại trang và thử lại.';
            showMessage(message, true);
        });
    });

    $(document).on('click', '[data-delete-url]', function () {
        if (!window.confirm('Bạn có chắc chắn muốn xóa bản ghi này?')) {
            return;
        }
        const token = $('input[name="__RequestVerificationToken"]').first().val();
        $.ajax({
            url: $(this).data('delete-url'),
            method: 'POST',
            headers: { 'RequestVerificationToken': token, 'X-Requested-With': 'XMLHttpRequest' }
        }).done(result => {
            showMessage(result.message, !result.success);
            if (result.success) {
                reloadAllTables();
            }
        }).fail(() => showMessage('Không thể xóa dữ liệu. Vui lòng thử lại.', true));
    });

    $(document).on('submit', '.filter-form', function (event) {
        event.preventDefault();
        reloadAllTables();
    });

    $(document).on('change', '.filter-form select', function () {
        reloadAllTables();
    });

    $(document).on('click', '[data-page]', function () {
        const page = Number($(this).data('page'));
        if (page > 0 && !$(this).closest('.page-item').hasClass('disabled')) {
            reloadAllTables(page);
        }
    });

    modalElement?.addEventListener('hidden.bs.modal', () => {
        modalContent.innerHTML = '';
        document.querySelectorAll('.modal-backdrop').forEach(backdrop => backdrop.remove());
        document.body.classList.remove('modal-open');
        document.body.style.removeProperty('overflow');
        document.body.style.removeProperty('padding-right');
    });
})();
