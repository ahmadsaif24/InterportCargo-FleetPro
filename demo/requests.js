function requestForm(r) {
  const edit = !db.staff && (!r || ['Rejected', 'Not submitted'].includes(r.status));
  const decide = db.staff && r?.status === 'Pending approval';
  app.innerHTML = '<section class="dashboard-page new-quotation-request-page staff-review-page">' + title(db.staff ? 'Review Quotation Request' : r ? 'Quotation Request · RQ-' + r.id : 'New Quotation Request', 'Quotation request') + (r?.reason ? '<div class="notice">' + e(r.reason) + '</div>' : '') + '<form id="request" class="quotation-request-form">' + $('#inputs').innerHTML + (decide ? panel('Review Decision', '<div class="request-form-field"><label for="reason">Customer rejection message</label><textarea id="reason" maxlength="250"></textarea></div>') : '') + actions(link(edit ? 'Cancel' : 'Back', db.staff ? 'dashboard' : 'requests') + (edit ? '<button class="btn-secondary" value="draft" formnovalidate>Save Draft</button><button class="btn-primary" value="send">Create Quotation Request</button>' : decide ? '<button class="btn-secondary" value="reject">Reject Request</button><button class="btn-primary" value="accept">Accept Request</button>' : '')) + '</form></section>';
  const form = $('#request');
  for (const x of form.querySelectorAll('[name]')) {
    const k = x.name;
    x.id = k;
    if (x.type === 'checkbox') x.checked = !!r?.[k];else x.value = profile[k] ?? r?.[k] ?? (k === 'NumberOfContainers' ? 1 : '');
    if (k === 'NumberOfContainers') x.max = 99;
    if (k in fields && k !== 'SpecialRequirements') x.required = true;
    x.disabled = !edit;
  }
  form.onsubmit = ev => {
    ev.preventDefault();
    const action = ev.submitter.value;
    if (decide) {
      if (action === 'reject') {
        r.reason = $('#reason').value.trim();
        if (!r.reason) return alert('Add a reason for the customer.');
        r.status = 'Rejected';
        return update('RQ-' + r.id + ' rejected. ' + r.reason, 'dashboard');
      }
      Object.assign(r, {
        status: 'Accepted',
        quote: 'Draft',
        lines: [['Transport', +r.NumberOfContainers, 0]],
        discounts: [],
        charges: [],
        small: +r.NumberOfContainers,
        large: 0
      });
      return update('RQ-' + r.id + ' accepted. Prepare QT-' + r.id + '.', 'prepare/' + r.id);
    }
    if (!edit) return;
    const data = new FormData(form),
      obj = {};
    for (const k in fields) obj[k] = String(data.get(k) || '').trim();
    for (const k in checks) obj[k] = data.has(k);
    if (action === 'send' && (!obj.SourceLocation || !obj.DestinationLocation || !obj.PackageNature)) return alert('Enter the route and package details.');
    if (action === 'send' && obj.SourceLocation.toLowerCase() === obj.DestinationLocation.toLowerCase()) return alert('Enter different locations.');
    if (!r) {
      r = {
        id: db.rows[0].id + 1
      };
      db.rows.unshift(r);
    }
    Object.assign(r, obj, {
      status: action === 'send' ? 'Pending approval' : 'Not submitted',
      reason: '',
      date: new Date().toLocaleDateString('en-AU')
    });
    update('RQ-' + r.id + (action === 'send' ? ' submitted for staff review.' : ' saved as a draft.'), 'dashboard');
  };
}
const details = r => Object.entries({
  ...fields,
  job: 'Nature of job'
}).map(([k, v]) => [v, e(k === 'job' ? job(r) : r[k] || '—')]);
const parts = {
  lines: 'Line Items',
  charges: 'Additional Charges',
  discounts: 'Discounts'
};
