const $ = s => document.querySelector(s),
  app = $('#app'),
  key = 'fleetpro.portal.v2';
const e = v => String(v ?? '').replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;');
const icon = (name, size = 21) => '<svg aria-hidden="true" width="' + size + '" height="' + size + '" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round" stroke-linecap="round"><path d="' + {
  Dashboard: 'M3 3h7v10H3z M14 3h7v6h-7z M3 17h7v4H3z M14 13h7v8h-7z',
  Quotations: 'M5 2h10l4 4v16H5z M15 2v5h4 M14 10h-4v3h4v3h-4 M12 9v8',
  Notifications: 'M3 18h18l-2-3V10a7 7 0 0 0-14 0v5z M10 21h4 M12 2v1',
  requests: 'M5 3h14v18H5z M8 8h8M8 12h8M8 16h5',
  bookings: 'M3 5h18v16H3zM7 2v6M17 2v6M3 10h18M9 15l2 2 4-4',
  deliveries: 'M2 6h12v11H8m-4 0H2V6m12 4h5l3 4v3h-2m-4 0h-2M8 18a2 2 0 1 1-4 0 2 2 0 1 1 4 0m12 0a2 2 0 1 1-4 0 2 2 0 1 1 4 0',
  View: 'M2 12Q12 -3 22 12Q12 27 2 12z M15 12a3 3 0 1 1-6 0 3 3 0 1 1 6 0',
  Edit: 'M3 21l1-5L17 3l4 4L8 20zM14 6l4 4',
  Filter: 'M3 4h18l-7 9v6l-4 2v-8z',
  Print: 'M6 8V3h12v5M6 17H2V9h20v8h-4M6 14h12v7H6z',
  Download: 'M12 3v12m-5-5 5 5 5-5M4 16v5h16v-5',
  Expand: 'M3 14v7h7m-7 0L21 3m-7 0h7v7'
}[name] + '"/></svg>';
const profile = {
  CustomerName: 'Alex Morgan',
  CompanyName: 'Harbour Supply Co.',
  CustomerEmail: 'alex@example.test',
  PhoneNumber: '0491 570 006'
};
const fields = {
  SourceLocation: 'Source Location',
  DestinationLocation: 'Destination Location',
  NumberOfContainers: 'Number of containers',
  PackageNature: 'Nature of package',
  SpecialRequirements: 'Special Requirements'
};
const checks = {
  IsImport: 'Import',
  IsExport: 'Export',
  RequiresPacking: 'Storage / Packing',
  RequiresUnpacking: 'Delivery / Unpacking',
  RequiresQuarantine: 'Quarantine',
  RequiresFumigation: 'Fumigation'
};
const make = (id, status, from, to, cargo, n, quote, price) => ({
  id,
  status,
  SourceLocation: from,
  DestinationLocation: to,
  PackageNature: cargo,
  NumberOfContainers: n,
  IsImport: true,
  date: '12 Jun 2026',
  quote,
  lines: [['Freight', n, price || 520]],
  charges: [],
  discounts: [],
  small: n,
  large: 0
});
const seed = () => ({
  staff: false,
  rows: [make(105, 'Not submitted', 'Brisbane', 'Milton', 'Paper', 1), make(104, 'Pending approval', 'Brisbane', 'Toowoomba', 'Machine parts', 2), make(103, 'Accepted', 'Gold Coast', 'Brisbane', 'Office furniture', 1, 'Pending', 780), make(102, 'Accepted', 'Brisbane', 'Sunshine Coast', 'Paper supplies', 3, 'Accepted', 420), make(101, 'Accepted', 'Ipswich', 'Brisbane', 'Timber', 1, 'Draft', 340)],
  events: ['Quotation QT-103 was sent for review', 'Booking BK-102 is awaiting approval']
});
let db = JSON.parse(sessionStorage.getItem(key) || 'null') || seed();
const cash = v => Number(v).toLocaleString('en-AU', {
  style: 'currency',
  currency: 'AUD'
});
const subtotal = l => l.reduce((s, a) => s + Math.round(a[1] * a[2] * 100), 0) / 100;
const total = r => subtotal(r.lines) + subtotal(r.charges) - subtotal(r.discounts);
const status = v => '<span class="dashboard-status ' + v.toLowerCase().replaceAll(' ', '-') + '">' + v + '</span>';
const link = (label, to, c = 'btn-secondary') => '<a class="' + c + '" href="#' + to + '">' + label + '</a>';
const row = a => '<tr>' + a.map(x => '<td>' + x + '</td>').join('') + '</tr>';
const table = (headers, rows, c = 'overview-table') => '<div class="overview-table-wrap"><table class="' + c + '"><thead><tr>' + headers.map(x => '<th>' + x + '</th>').join('') + '</tr></thead><tbody>' + (rows.join('') || '<tr><td colspan="' + headers.length + '">No matching records</td></tr>') + '</tbody></table></div>';
const panel = (label, html) => '<section class="request-form-panel"><div class="request-form-section-title"><h2>' + label + '</h2></div>' + html + '</section>';
const title = (h, sub = db.staff ? 'Staff portal' : 'Customer portal', extra = '') => '<header class="overview-header"><div><p class="section-label">' + sub + '</p><h1>' + h + '</h1></div>' + extra + '</header>';
const actions = buttons => '<div class="quotation-request-actions">' + buttons + '</div>';
const job = r => Object.keys(checks).filter(k => r[k]).map(k => checks[k]).join(', ') || 'Transport';
const requests = () => db.rows.filter(r => !db.staff || r.status !== 'Not submitted');
const quotes = () => db.rows.filter(r => r.quote && (db.staff || r.quote !== 'Draft'));
const bookings = () => db.rows.filter(r => r.quote === 'Accepted').map(r => ['BK-' + r.id, job(r), 'Pending']).concat([['BK-098', 'Export', 'Confirmed'], ['BK-097', 'Storage', 'Processing']]);
const deliveries = [['DL-082', 'Lytton', '18 Jun 2026', 'In progress'], ['DL-081', 'Brisbane', '19 Jun 2026', 'Confirmed']];
const find = id => db.rows.find(r => r.id === Number(id));
const save = () => sessionStorage.setItem(key, JSON.stringify(db));
function go(to) {
  if (location.hash === '#' + to) render();else location.hash = to;
}
function update(msg, to) {
  db.events.unshift(msg);
  save();
  go(to);
  setTimeout(() => {
    $('#message').textContent = msg;
    $('#message').className = 'notice';
  }, 60);
}
function switchPortal(staff) {
  db.staff = staff;
  save();
  go('dashboard');
}
function reset() {
  db = seed();
  switchPortal(false);
}
function activity() {
  return db.events.map((m, i) => '<div class="activity-item"><span class="activity-dot"></span><div><p>' + e(m) + '</p><small>' + (i === 0 ? 'Latest update' : 'Earlier') + '</small></div></div>').join('');
}
const openReq = r => '<a class="table-icon-action" aria-label="Open request RQ-' + r.id + '" href="#request/' + r.id + '">' + icon(['Not submitted', 'Rejected'].includes(r.status) ? 'Edit' : 'View', 17) + '</a>';
const openQuote = r => link(r.quote === 'Draft' ? 'Prepare' : 'View', (r.quote === 'Draft' ? 'prepare/' : 'review/') + r.id, 'table-view-button');
function downloadList(name) {
  const data = name === 'requests' ? requests().map(r => ['RQ-' + r.id, r.date, r.status]) : quotes().map(r => ['QT-' + r.id, r.quote, total(r).toFixed(2)]);
  const a = document.createElement('a');
  a.download = name + '.csv';
  a.href = URL.createObjectURL(new Blob([data.map(x => x.join(',')).join('\n')], {
    type: 'text/csv'
  }));
  a.click();
  setTimeout(() => URL.revokeObjectURL(a.href), 500);
}
