(function () {
    const form = document.getElementById('order-form');
    if (!form) return;
    const body = document.querySelector('#order-cart tbody');
    const add = document.getElementById('add-line');
    const supplier = document.getElementById('SupplierId');
    let loading = false;
    const updateTotal = () => {
        let sum = 0;
        body.querySelectorAll('.cart-line').forEach(row => {
            const option = row.querySelector('select')?.selectedOptions[0];
            const quantity = Number(row.querySelector('.quantity-input').value);
            sum += Number(option?.dataset.price || 0) * (quantity > 0 ? quantity : 0);
        });
        const total = document.getElementById('cart-total');
        if (document.querySelector('#order-cart').dataset.editable !== 'true') { total.textContent = ''; return; }
        total.textContent = total.dataset.label + ': ' + new Intl.NumberFormat(document.documentElement.lang, { minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(sum) + ' ' + total.dataset.currency;
    };
    const reindex = () => {
        body.querySelectorAll('.cart-line').forEach((row, i) => {
            row.querySelectorAll('[name]').forEach(el => { el.name = el.name.replace(/Lines\[\d+\]/g, 'Lines[' + i + ']'); el.id = el.name.replace(/\W/g, '_'); });
            row.querySelectorAll('[data-valmsg-for]').forEach(el => el.dataset.valmsgFor = el.dataset.valmsgFor.replace(/Lines\[\d+\]/g, 'Lines[' + i + ']'));
        });
        if (window.jQuery && $.validator?.unobtrusive) { $(form).removeData('validator').removeData('unobtrusiveValidation'); $.validator.unobtrusive.parse(form); }
        updateTotal();
    };
    add?.addEventListener('click', () => {
        const first = body.querySelector('.cart-line');
        if (!first || loading) return;
        const row = first.cloneNode(true); row.querySelectorAll('select').forEach(el => el.value = '');
        row.querySelector('.quantity-input').value = '1';
        row.querySelectorAll('.field-validation-error').forEach(el => { el.textContent = ''; el.className = 'field-validation-valid'; });
        row.querySelectorAll('.input-validation-error').forEach(el => el.classList.remove('input-validation-error'));
        body.appendChild(row); reindex();
    });
    body.addEventListener('click', event => {
        if (!event.target.closest('.remove-line')) return;
        const row = event.target.closest('.cart-line');
        if (body.children.length > 1) row.remove(); else { row.querySelector('select').value = ''; row.querySelector('.quantity-input').value = '1'; }
        reindex();
    });
    body.addEventListener('input', updateTotal); body.addEventListener('change', updateTotal);
    supplier?.addEventListener('change', async () => {
        loading = true; if (add) add.disabled = true;
        const submit = form.querySelector('button[type=submit], button.btn-primary'); if (submit) submit.disabled = true;
        const oldSelect = body.querySelector('select'); const emptyText = oldSelect?.options[0]?.textContent || '—';
        try {
            const response = await fetch(supplier.dataset.productsUrl + '?supplierId=' + encodeURIComponent(supplier.value));
            if (!response.ok) throw new Error('Products unavailable');
            const products = await response.json();
            while (body.children.length > 1) body.lastElementChild.remove();
            body.querySelectorAll('select').forEach(select => {
                select.replaceChildren(new Option(emptyText, ''));
                products.forEach(product => { const option = new Option(product.sku + ' · ' + product.name + ' (' + product.unitPrice.toFixed(2) + ')', product.id); option.dataset.price = product.unitPrice; select.appendChild(option); });
            });
            body.querySelector('.quantity-input').value = '1'; reindex();
        } catch (_) {
            window.location.assign('/Orders/Create?supplierId=' + encodeURIComponent(supplier.value));
        } finally { loading = false; if (add) add.disabled = false; if (submit) submit.disabled = false; }
    });
    form.addEventListener('submit', event => {
        if (loading) { event.preventDefault(); return; }
        reindex();
        if (window.jQuery && !$(form).valid()) return;
        form.querySelectorAll('button.btn-primary').forEach(button => { button.disabled = true; });
    });
    updateTotal();
})();
