function prepare(record) {
  const r = structuredClone(record);
  function paint() {
    const groups = Object.keys(parts).map(k => {
      const line = k === 'lines';
      return '<section class="request-form-panel prepare-quotation-' + {
        lines: 'line-items',
        charges: 'additional-charges',
        discounts: 'discounts'
      }[k] + '"><div class="request-form-section-title"><h2>' + parts[k] + '</h2></div><div class="prepare-quotation-table-wrap">' + table(line ? ['Description', 'Qty', 'Rate', 'Total', ''] : ['Description', 'Amount', ''], r[k].map((a, i) => {
        const input = j => '<input aria-label="' + parts[k] + ' ' + (i + 1) + ' ' + ['description', 'quantity', 'amount'][j] + '" data-item="' + k + ':' + i + ':' + j + '" ' + (j ? 'type="number" min="' + (j === 1 ? 1 : 0) + '" max="999999" step="' + (j === 1 ? 1 : 0.01) + '"' : 'maxlength="65"') + ' value="' + e(a[j]) + '" required>';
        return row([input(0), ...(line ? [input(1)] : []), input(2), ...(line ? ['<span id="cost' + i + '"></span>'] : []), '<button type="button" class="row-remove" aria-label="Remove row" data-remove="' + k + ':' + i + '">×</button>']);
      }), 'prepare-quotation-table') + '</div><button type="button" class="add-row-button" data-add="' + k + '">＋ ' + {
        lines: 'Add Line Item',
        charges: 'Add Charge',
        discounts: 'Apply Discount'
      }[k] + '</button></section>';
    }).join('');
    app.innerHTML = '<section class="dashboard-page prepare-quotation-page"><form id="pricing" class="prepare-quotation-form"><header class="prepare-quotation-header"><div><h1>Prepare Quotation</h1><p class="prepare-quotation-number">QT-' + r.id + '</p></div><small>Sample rates in AUD · Enter amounts manually</small></header><div class="prepare-quotation-grid"><section class="request-form-panel prepare-quotation-job-details"><div class="request-form-section-title"><h2>Job Details (From request)</h2></div><dl class="job-details-list">' + details(r).map(([k, v]) => '<dt>' + k + '</dt><dd>' + v + '</dd>').join('') + '</dl><div class="container-counts">' + ['small', 'large'].map((k, i) => '<div class="request-form-field"><label for="' + k + '">' + (i ? 40 : 20) + 'ft containers</label><input type="number" required min="0" id="' + k + '" value="' + r[k] + '"></div>').join('') + '</div></section>' + groups + '<section class="request-form-panel prepare-quotation-totals"><div class="request-form-section-title"><h2>Total</h2></div><div class="totals-stack" id="totals"></div></section></div><div class="prepare-quotation-actions prepare-quotation-actions-footer">' + link('Cancel', 'quotes') + '<button class="btn-secondary" value="draft">Save Draft</button><button class="btn-primary" value="send">Send Quotation</button></div></form></section>';
    const calc = () => {
      r.lines.forEach((a, i) => $('#cost' + i).textContent = cash(a[1] * a[2]));
      $('#totals').innerHTML = Object.keys(parts).map(k => '<div class="totals-row"><span>' + parts[k] + '</span><b>' + (k === 'discounts' ? '−' : '') + cash(subtotal(r[k])) + '</b></div>').join('') + '<div class="totals-row totals-final"><span>Total (AUD)</span><strong>' + cash(total(r)) + '</strong></div>';
    };
    calc();
    $('#pricing').oninput = ({
      target: x
    }) => {
      if (x.dataset.item) {
        const [k, i, j] = x.dataset.item.split(':');
        r[k][i][j] = j === '0' ? x.value : +x.value;
      } else if (['small', 'large'].includes(x.id)) r[x.id] = +x.value;
      calc();
    };
    for (const b of app.querySelectorAll('[data-add]')) b.onclick = () => {
      r[b.dataset.add].push(['', 1, 0]);
      paint();
    };
    for (const b of app.querySelectorAll('[data-remove]')) b.onclick = () => {
      const [k, i] = b.dataset.remove.split(':');
      r[k].splice(+i, 1);
      paint();
    };
    $('#pricing').onsubmit = ev => {
      ev.preventDefault();
      const send = ev.submitter.value === 'send';
      if (send && r.small + r.large !== Number(r.NumberOfContainers)) return alert('Container counts must match the request.');
      if (send && total(r) <= 0) return alert('Enter a positive quotation total.');
      if (send) {
        r.quote = 'Pending';
        r.issued = new Date().toLocaleDateString('en-AU');
      }
      Object.assign(record, r);
      update('QT-' + r.id + (send ? ' sent for customer review.' : ' saved as a staff draft.'), 'quotes');
    };
  }
  paint();
}
function review(r) {
  const canRespond = !db.staff && r.quote === 'Pending';
  app.innerHTML = '<section class="quotation-detail-page"><header class="quotation-detail-header"><h1>Quotation</h1><p class="quotation-number">QT-' + r.id + ' ' + status(r.quote) + '</p></header><div class="quotation-detail-grid"><aside class="job-details-card"><h2>Job Details</h2><ul class="job-details-list">' + details(r).map(([a, b]) => '<li><b>' + a + ':</b> ' + b + '</li>').join('') + '<li>' + r.small + ' × 20ft, ' + r.large + ' × 40ft</li></ul>' + (canRespond ? '<p class="booking-note">*Accepting this quotation will generate a booking request</p>' : '') + '<div class="job-details-footer">' + link('← Back to quotations', 'quotes', 'job-details-back') + '</div></aside><article class="charges-card">' + table(['Description', 'Qty', 'Rate', 'Total'], r.lines.map(([d, q, p]) => row([e(d), q, cash(p), cash(p * q)])), 'charges-table') + ['charges', 'discounts'].map(k => '<section class="charges-block"><h3 class="charges-block-title">' + parts[k] + '</h3>' + (r[k].map(([d, q, p]) => '<div class="charges-block-row"><span>' + e(d) + '</span><span>' + cash(p) + '</span></div>').join('') || 'None') + '</section>').join('') + '<div class="charges-total"><span>Total (AUD)</span><b>' + cash(total(r)) + '</b></div></article></div>' + (canRespond ? '<section class="request-form-panel review-decision-panel"><h2>Respond to Quotation</h2><label for="reply">Message to quotation officer</label><textarea maxlength="250" id="reply"></textarea>' + actions('<button id="reject" class="btn-secondary">Reject Quotation</button><button id="accept" class="btn-primary">Accept Quotation</button>') + '</section>' : r.reply ? '<p>' + e(r.reply) + '</p>' : '') + '</section>';
  if (canRespond) for (const [button, s] of [['accept', 'Accepted'], ['reject', 'Rejected']]) $('#' + button).onclick = () => {
    r.quote = s;
    r.reply = $('#reply').value.trim();
    update('QT-' + r.id + ' ' + s.toLowerCase() + (s === 'Accepted' ? '. Booking BK-' + r.id + ' created.' : '.'), 'dashboard');
  };
}
