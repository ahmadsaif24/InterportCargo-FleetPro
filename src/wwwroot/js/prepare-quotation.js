(function () {
    'use strict';

    const form = document.querySelector('[data-prepare-quotation]');
    if (!form) return;

    const rateScheduleEl = document.getElementById('rate-schedule-data');
    const rateSchedule = rateScheduleEl ? JSON.parse(rateScheduleEl.textContent || '{}') : {};

    const tableSchemas = {
        lineItems: {
            inputPrefix: 'Input.LineItems',
            buildCells: function (index) {
                return ''
                    + cell(`<input name="Input.LineItems[${index}].Description" placeholder="Description" />`)
                    + numericCell(`<input name="Input.LineItems[${index}].Quantity" type="number" min="1" value="1" data-qty />`)
                    + numericCell(`<input name="Input.LineItems[${index}].UnitPrice" type="number" step="0.01" min="0" value="0" data-rate />`)
                    + numericCell('<span data-line-total>0.00</span>')
                    + removeCell();
            }
        },
        additionalCharges: {
            inputPrefix: 'Input.AdditionalCharges',
            buildCells: function (index) {
                return ''
                    + cell(`<input name="Input.AdditionalCharges[${index}].Description" placeholder="Charge type" />`)
                    + numericCell(`<input name="Input.AdditionalCharges[${index}].Amount" type="number" step="0.01" min="0" value="0" data-amount />`)
                    + removeCell();
            }
        },
        discounts: {
            inputPrefix: 'Input.Discounts',
            buildCells: function (index) {
                return ''
                    + cell(`<input name="Input.Discounts[${index}].Description" placeholder="Discount type" />`)
                    + numericCell(`<input name="Input.Discounts[${index}].Amount" type="number" step="0.01" min="0" value="0" data-amount />`)
                    + removeCell();
            }
        }
    };

    function cell(html) { return `<td>${html}</td>`; }
    function numericCell(html) { return `<td class="numeric">${html}</td>`; }
    function removeCell() { return '<td><button type="button" class="row-remove" data-remove aria-label="Remove row">×</button></td>'; }

    form.addEventListener('click', function (event) {
        const addButton = event.target.closest('[data-add-row]');
        if (addButton) {
            event.preventDefault();
            addRow(addButton.getAttribute('data-add-row'));
            return;
        }

        const removeButton = event.target.closest('[data-remove]');
        if (removeButton) {
            event.preventDefault();
            const row = removeButton.closest('[data-row]');
            const tbody = row?.parentElement;
            row?.remove();
            if (tbody) reindexRows(tbody);
            recalculate();
            return;
        }

        const suggestion = event.target.closest('[data-apply-suggestion]');
        if (suggestion) {
            event.preventDefault();
            applySuggestion(suggestion);
        }
    });

    form.addEventListener('input', function (event) {
        if (event.target.matches('[data-qty], [data-rate], [data-amount]')) {
            recalculate();
        }
        if (event.target.matches('[data-twenty-count], [data-forty-count]')) {
            renderBreakdown();
            updateAllocationHint();
            recalculate();
        }
    });


    function addRow(tableKey) {
        const table = form.querySelector(`[data-table="${tableKey}"]`);
        if (!table) return;
        const tbody = table.querySelector('[data-rows]');
        const index = tbody.querySelectorAll('[data-row]').length;
        const tr = document.createElement('tr');
        tr.setAttribute('data-row', '');
        tr.innerHTML = tableSchemas[tableKey].buildCells(index);
        tbody.appendChild(tr);
        recalculate();
    }

    function reindexRows(tbody) {
        const tableKey = tbody.closest('[data-table]')?.getAttribute('data-table');
        if (!tableKey) return;
        const prefix = tableSchemas[tableKey].inputPrefix;
        const rows = tbody.querySelectorAll('[data-row]');
        rows.forEach(function (row, index) {
            row.querySelectorAll('input').forEach(function (input) {
                const name = input.getAttribute('name') || '';
                input.setAttribute('name', name.replace(/\[\d+\]/, `[${index}]`).replace(/^[^[]+/, prefix));
            });
        });
    }

    function updateAllocationHint() {
        const hint = form.querySelector('[data-allocation-hint]');
        if (!hint) return;

        const wrapper = form.querySelector('.container-counts');
        const requested = parseInt(wrapper?.getAttribute('data-requested-containers') || '', 10);
        if (!Number.isFinite(requested)) return;

        const counts = readCounts();
        const allocated = counts.twenty + counts.forty;

        const status = allocated === requested ? 'match' : 'mismatch';
        hint.setAttribute('data-status', status);

        if (allocated === requested) {
            hint.innerHTML = `<strong>${allocated} of ${requested}</strong> containers allocated — ready to send.`;
        } else {
            const diff = requested - allocated;
            const detail = diff > 0
                ? `${diff} more to allocate`
                : `${-diff} too many`;
            hint.innerHTML = `<strong>${allocated} of ${requested}</strong> containers allocated — ${detail}.`;
        }
    }

    function readCounts() {
        return {
            twenty: parseInt(form.querySelector('[data-twenty-count]')?.value || '0', 10) || 0,
            forty: parseInt(form.querySelector('[data-forty-count]')?.value || '0', 10) || 0
        };
    }

    function computeRateScheduleSubtotal(counts) {
        let total = 0;
        if (counts.twenty > 0) {
            total += sumRates('20') * counts.twenty;
        }
        if (counts.forty > 0) {
            total += sumRates('40') * counts.forty;
        }
        return total;
    }

    function sumRates(key) {
        const rows = rateSchedule[key];
        if (!Array.isArray(rows)) return 0;
        return rows.reduce(function (acc, row) { return acc + (Number(row.unitPrice) || 0); }, 0);
    }

    function renderBreakdown() {
        const target = form.querySelector('[data-schedule-breakdown]');
        if (!target) return;

        const counts = readCounts();
        if (counts.twenty <= 0 && counts.forty <= 0) {
            target.innerHTML = '<p class="rate-schedule-empty">Enter a container count to see the rate-schedule breakdown.</p>';
            updateScheduleSummary(0);
            return;
        }

        const containerMix = [
            { key: '20', label: '20ft', count: counts.twenty },
            { key: '40', label: '40ft', count: counts.forty }
        ];

        let html = '';
        let chargesTotal = 0;
        containerMix.forEach(function (mix) {
            if (mix.count <= 0) return;
            const rows = rateSchedule[mix.key];
            if (!Array.isArray(rows)) return;
            const groupTotal = sumRates(mix.key) * mix.count;
            chargesTotal += groupTotal;
            html += `<div class="rate-schedule-group">`;
            html += `<h4>${mix.count} × ${mix.label} container${mix.count === 1 ? '' : 's'}</h4>`;
            html += '<table class="rate-schedule-table"><thead><tr><th>Charge</th><th class="numeric">Rate</th><th class="numeric">Qty</th><th class="numeric">Line Total</th></tr></thead><tbody>';
            rows.forEach(function (rateRow) {
                const lineTotal = (Number(rateRow.unitPrice) || 0) * mix.count;
                html += `<tr>`
                    + `<td>${escapeText(rateRow.description)}</td>`
                    + `<td class="numeric">$${formatMoney(rateRow.unitPrice)}</td>`
                    + `<td class="numeric">${mix.count}</td>`
                    + `<td class="numeric">$${formatMoney(lineTotal)}</td>`
                    + `</tr>`;
            });
            html += `<tr class="rate-schedule-group-total"><td colspan="3" class="numeric">Subtotal (${mix.count} × ${mix.label})</td><td class="numeric">$${formatMoney(groupTotal)}</td></tr>`;
            html += '</tbody></table></div>';
        });

        const gst = Math.round(chargesTotal * 0.10 * 100) / 100;
        const containerTotal = chargesTotal + gst;

        html += '<table class="rate-schedule-table rate-schedule-summary-table"><tbody>';
        html += `<tr><td>Container charges subtotal</td><td class="numeric">$${formatMoney(chargesTotal)}</td></tr>`;
        html += `<tr><td>GST (10%)</td><td class="numeric">$${formatMoney(gst)}</td></tr>`;
        html += `<tr class="rate-schedule-grand-total"><td>Container total (incl. GST)</td><td class="numeric">$${formatMoney(containerTotal)}</td></tr>`;
        html += '</tbody></table>';

        target.innerHTML = html;
        updateScheduleSummary(containerTotal);
    }

    function updateScheduleSummary(value) {
        const el = form.querySelector('[data-schedule-subtotal]');
        if (el) el.textContent = '$' + formatMoney(value);
    }

    function applySuggestion(button) {
        const description = button.getAttribute('data-description') || 'Discount';
        const percentage = parseFloat(button.getAttribute('data-percentage') || '0') || 0;
        const amount = percentage > 0
            ? roundMoney(getDiscountBase() * percentage)
            : parseFloat(button.getAttribute('data-amount') || '0') || 0;

        const tbody = form.querySelector('[data-table="discounts"] [data-rows]');
        if (!tbody) return;

        const duplicate = Array.from(tbody.querySelectorAll('input[name$=".Description"]'))
            .some(function (input) { return (input.value || '').trim().toLowerCase() === description.toLowerCase(); });
        if (duplicate) return;

        const index = tbody.querySelectorAll('[data-row]').length;
        const tr = document.createElement('tr');
        tr.setAttribute('data-row', '');
        if (percentage > 0) {
            tr.setAttribute('data-percentage-discount', percentage.toString());
        }
        tr.innerHTML = ''
            + cell(`<input name="Input.Discounts[${index}].Description" value="${escapeAttr(description)}" placeholder="Discount type" />`)
            + numericCell(`<input name="Input.Discounts[${index}].Amount" type="number" step="0.01" min="0" value="${amount}" data-amount ${percentage > 0 ? 'readonly' : ''} />`)
            + removeCell();
        tbody.appendChild(tr);
        recalculate();
    }

    function recalculate() {
        let lineItemsTotal = 0;
        form.querySelectorAll('[data-table="lineItems"] [data-row]').forEach(function (row) {
            const qty = parseFloat(row.querySelector('[data-qty]')?.value || '0') || 0;
            const rate = parseFloat(row.querySelector('[data-rate]')?.value || '0') || 0;
            const total = qty * rate;
            const cell = row.querySelector('[data-line-total]');
            if (cell) cell.textContent = formatMoney(total);
            lineItemsTotal += total;
        });

        const scheduleTotal = computeRateScheduleSubtotal(readCounts());
        const gst = Math.round(scheduleTotal * 0.10 * 100) / 100;
        const subtotal = lineItemsTotal + scheduleTotal + gst;

        let additional = 0;
        form.querySelectorAll('[data-table="additionalCharges"] [data-row]').forEach(function (row) {
            additional += parseFloat(row.querySelector('[data-amount]')?.value || '0') || 0;
        });

        updatePercentageDiscountRows(subtotal + additional);

        let discount = 0;
        form.querySelectorAll('[data-table="discounts"] [data-row]').forEach(function (row) {
            discount += parseFloat(row.querySelector('[data-amount]')?.value || '0') || 0;
        });

        const total = Math.max(0, subtotal + additional - discount);

        setText('[data-subtotal]', '$' + formatMoney(subtotal));
        setText('[data-additional-total]', '$' + formatMoney(additional));
        setText('[data-discount-total]', '-$' + formatMoney(discount));
        setText('[data-total]', '$' + formatMoney(total));
        updateSuggestionPreviews(subtotal + additional);
        updateSuggestionVisibility(subtotal + additional);
    }

    function getDiscountBase() {
        const subtotal = parseMoney(form.querySelector('[data-subtotal]')?.textContent);
        const additional = parseMoney(form.querySelector('[data-additional-total]')?.textContent);
        return subtotal + additional;
    }

    function updatePercentageDiscountRows(discountBase) {
        form.querySelectorAll('[data-table="discounts"] [data-row][data-percentage-discount]').forEach(function (row) {
            const percentage = parseFloat(row.getAttribute('data-percentage-discount') || '0') || 0;
            const input = row.querySelector('[data-amount]');
            if (!input || percentage <= 0) return;
            input.value = roundMoney(discountBase * percentage).toFixed(2);
        });
    }

    function updateSuggestionPreviews(discountBase) {
        form.querySelectorAll('[data-apply-suggestion]').forEach(function (button) {
            const percentage = parseFloat(button.getAttribute('data-percentage') || '0') || 0;
            const amountEl = button.querySelector('[data-suggestion-amount]');
            if (!amountEl || percentage <= 0) return;
            amountEl.textContent = '-$' + formatMoney(discountBase * percentage);
        });
    }

    function updateSuggestionVisibility(discountBase) {
        const suggestion = form.querySelector('[data-suggested-discount]');
        if (!suggestion) return;

        const wrapper = form.querySelector('.container-counts');
        const requested = parseInt(wrapper?.getAttribute('data-requested-containers') || '', 10);
        const counts = readCounts();
        const allocated = counts.twenty + counts.forty;
        const allocationReady = Number.isFinite(requested)
            ? allocated === requested
            : allocated > 0;
        const shouldShow = allocationReady && discountBase > 0;

        suggestion.hidden = !shouldShow;
        if (!shouldShow) {
            suggestion.removeAttribute('open');
        }
    }

    function setText(selector, value) {
        const el = form.querySelector(selector);
        if (el) el.textContent = value;
    }

    function formatMoney(value) {
        const n = Number(value) || 0;
        return roundMoney(n).toLocaleString('en-AU', {
            minimumFractionDigits: 2,
            maximumFractionDigits: 2
        });
    }

    function roundMoney(value) {
        return Math.round((Number(value) || 0) * 100) / 100;
    }

    function parseMoney(value) {
        return parseFloat(String(value || '').replace(/[^0-9.-]/g, '')) || 0;
    }

    function escapeAttr(value) {
        return String(value || '')
            .replace(/&/g, '&amp;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;');
    }

    function escapeText(value) {
        return String(value || '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;');
    }

    renderBreakdown();
    updateAllocationHint();
    recalculate();
})();
