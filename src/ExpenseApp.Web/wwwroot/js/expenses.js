// expenses.js — client-side validation and UX enhancements for the expense form

(function () {
    'use strict';

    const amountInput = document.getElementById('amountInput');
    const descriptionInput = document.getElementById('descriptionInput');
    const descCounter = document.getElementById('descCounter');
    const receiptInput = document.getElementById('receipt');
    const receiptError = document.getElementById('receiptError');
    const receiptRequiredLabel = document.getElementById('receiptRequiredLabel');
    const submitBtn = document.getElementById('submitBtn');
    const expenseForm = document.getElementById('expenseForm');
    const expenseListEl = document.getElementById('expenseList');

    const MAX_FILE_SIZE = 5 * 1024 * 1024; // 5 MB
    const ALLOWED_TYPES = ['image/jpeg', 'image/png', 'application/pdf'];
    // receiptThreshold is injected by the Razor page (window.receiptThreshold)
    const threshold = typeof receiptThreshold !== 'undefined' ? receiptThreshold : 25;

    // ── Description character counter ────────────────────────────────────────
    if (descriptionInput && descCounter) {
        descriptionInput.addEventListener('input', function () {
            const len = this.value.length;
            descCounter.textContent = len + ' / 150';
            descCounter.style.color = len > 130 ? 'red' : '';
        });
    }

    // ── Receipt field: show/hide required indicator ───────────────────────────
    function updateReceiptLabel() {
        if (!amountInput || !receiptRequiredLabel) return;
        const amount = parseFloat(amountInput.value) || 0;
        receiptRequiredLabel.textContent = amount > threshold ? '(Required)' : '(Optional)';
        receiptRequiredLabel.style.color = amount > threshold ? 'red' : '';
    }

    if (amountInput) {
        amountInput.addEventListener('input', updateReceiptLabel);
        updateReceiptLabel();
    }

    // ── Receipt file client-side validation ───────────────────────────────────
    let receiptValid = true;

    function validateReceiptFile(file) {
        if (!file) {
            receiptValid = true;
            receiptError.textContent = '';
            return;
        }
        if (!ALLOWED_TYPES.includes(file.type)) {
            receiptError.textContent = 'Receipt must be a JPEG, PNG, or PDF file.';
            receiptValid = false;
            return;
        }
        if (file.size === 0) {
            receiptError.textContent = 'Receipt file must not be empty.';
            receiptValid = false;
            return;
        }
        if (file.size > MAX_FILE_SIZE) {
            receiptError.textContent = 'Receipt file must not exceed 5 MB.';
            receiptValid = false;
            return;
        }
        receiptError.textContent = '';
        receiptValid = true;
    }

    if (receiptInput && receiptError) {
        receiptInput.addEventListener('change', function () {
            validateReceiptFile(this.files[0] || null);
        });
    }

    // ── Disable submit button on form submission ───────────────────────────────
    if (expenseForm && submitBtn) {
        expenseForm.addEventListener('submit', function (e) {
            if (!receiptValid) {
                e.preventDefault();
                return;
            }
            submitBtn.disabled = true;
            submitBtn.textContent = 'Submitting…';
        });
    }

    // ── Load and render expense list ──────────────────────────────────────────
    function renderExpenses(expenses) {
        if (!expenseListEl) return;
        if (!expenses || expenses.length === 0) {
            expenseListEl.innerHTML = '<p class="text-muted">No expenses recorded yet.</p>';
            return;
        }
        const rows = expenses.map(function (e) {
            return '<tr>'
                + '<td>' + escHtml(e.date) + '</td>'
                + '<td>' + escHtml(e.expenseType) + '</td>'
                + '<td>' + escHtml(e.amount.toFixed(2)) + ' ' + escHtml(e.currencyCode) + '</td>'
                + '<td>' + escHtml(e.syncStatus) + '</td>'
                + '<td>' + escHtml(e.approvalStatus) + '</td>'
                + '</tr>';
        }).join('');
        expenseListEl.innerHTML = '<table class="table table-striped"><thead><tr>'
            + '<th>Date</th><th>Type</th><th>Amount</th><th>Sync</th><th>Approval</th>'
            + '</tr></thead><tbody>' + rows + '</tbody></table>';
    }

    function escHtml(str) {
        return String(str)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }

    if (expenseListEl) {
        fetch('/api/expenses')
            .then(function (r) { return r.ok ? r.json() : Promise.reject(r.status); })
            .then(renderExpenses)
            .catch(function () {
                expenseListEl.innerHTML = '<p class="text-danger">Unable to load expenses.</p>';
            });
    }
})();
