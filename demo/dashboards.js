function customerDashboard() {
  app.innerHTML = $('#customerPage').innerHTML;
  const sections = [['requests', 'Quotation requests', db.rows.length, db.rows.filter(r => r.status === 'Pending approval').length + ' awaiting approval'], ['quotes', 'Quotations', quotes().length, 'Accepted requests converted to quotes'], ['bookings', 'Active bookings', bookings().length, '2 processing this week'], ['deliveries', 'Deliveries', deliveries.length, '1 currently in progress']];
  $('.overview-metrics').innerHTML = sections.map(([id, label, n, desc]) => '<article class="metric-card"><span class="metric-icon">' + icon(id === 'quotes' ? 'Quotations' : id) + '</span><div><p>' + label + '</p><strong>' + n + '</strong><small>' + desc + '</small>' + link('View ' + (id === 'quotes' ? 'quotations' : id), id, 'metric-card-action') + '</div></article>').join('');
  $('#events').innerHTML = db.events.slice(0, 3).map((m, i) => '<div class="activity-item"><span class="activity-dot"></span><div><p>' + e(m) + '</p><small>' + (i ? 'Earlier' : 'Latest update') + '</small></div></div>').join('');
  for (const el of app.querySelectorAll('[data-tools]')) {
    const name = el.dataset.tools;
    for (const action of ['Filter', 'Print', 'Download', 'Expand']) {
      const b = document.createElement('button');
      b.title = action + ' ' + name;
      b.innerHTML = icon(action, 17);
      b.onclick = () => action === 'Print' ? window.print() : action === 'Download' ? downloadList(name) : go(name + (action === 'Filter' ? '/filter' : ''));
      el.append(b);
    }
  }
  const list = (id, values) => {
    $('[data-list=' + id + ']').innerHTML = values.map(row).join('');
  };
  list('requests', db.rows.slice(0, 4).map(r => ['RQ-' + r.id, r.date, status(r.status), openReq(r)]));
  list('quotes', quotes().slice(0, 4).map(r => ['QT-' + r.id, job(r), cash(total(r)), openQuote(r)]));
  list('bookings', bookings().slice(0, 4).map(([id, j, s]) => [id, j, status(s)]));
  list('deliveries', deliveries.map(([id, l, d, s], i) => [id, l, d, status(s), link('View', 'deliveries/' + i, 'table-view-button')]));
}
function staffDashboard(tab = 0) {
  app.innerHTML = $('#staffPage').innerHTML;
  const labels = ['Pending Validation', 'Rejected', 'Accepted'],
    groups = ['Pending approval', 'Rejected', 'Accepted'].map(s => requests().filter(r => r.status === s));
  $('#queue').innerHTML = '<div class="quotation-tabs">' + labels.map((v, i) => '<button class="quotation-tab ' + (tab === i ? 'active' : '') + '" onclick="staffDashboard(' + i + ')">' + v + ' (' + groups[i].length + ')</button>').join('') + '</div><div class="quotation-table-wrap quotation-tab-panel active">' + table(['Quotation Request ID', 'Customer', 'Company', 'Status', tab === 2 ? 'Quote ID' : 'Action'], groups[tab].map(r => row(['RQ-' + r.id, profile.CustomerName, profile.CompanyName, '<span class="status-pill ' + r.status.toLowerCase() + '">' + r.status + '</span>', tab === 2 ? link('QT-' + r.id, (r.quote === 'Draft' ? 'prepare/' : 'review/') + r.id, 'table-action-button') : link(tab ? 'View' : 'Review', 'request/' + r.id, 'table-action-button')])), 'quotation-requests-table') + '</div>';
}
function register(isQuote, filter = 'All') {
  const data = isQuote ? quotes() : requests(),
    k = isQuote ? 'quote' : 'status';
  const cols = isQuote ? ['Quotation Number', ...(db.staff ? ['Client Name'] : []), 'Date Issued', 'Status', 'Action'] : ['Request ID', 'Date', 'Status', 'Action'];
  const rows = data.filter(r => filter === 'All' || r[k] === filter).map(r => row([(isQuote ? 'QT-' : 'RQ-') + r.id, ...(isQuote && db.staff ? [profile.CustomerName] : []), isQuote ? r.issued || r.date : r.date, status(r[k]), isQuote ? openQuote(r) : openReq(r)]));
  app.innerHTML = '<section class="dashboard-page customer-overview quotation-requests-page">' + title(isQuote ? db.staff ? 'Quotations Dashboard' : 'Quotations' : 'Quotation Requests', undefined, isQuote ? '' : link('＋ New Quotation Request', 'new', 'btn-primary')) + '<article class="overview-panel quotation-requests-page-panel"><div class="quotation-table-toolbar"><label class="status-filter-form">Status <select id="filter">' + ['All', ...new Set(data.map(r => r[k]))].map(s => '<option ' + (s === filter ? 'selected' : '') + '>' + s + '</option>').join('') + '</select></label></div>' + table(cols, rows, db.staff ? 'dashboard-table' : 'overview-table clean-dashboard-table') + '</article></section>';
  $('#filter').onchange = ev => register(isQuote, ev.target.value);
}
