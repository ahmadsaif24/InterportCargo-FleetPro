function render() {
  window.scrollTo(0, 0);
  let [page, id] = location.hash.slice(1).split('/');
  if (page === 'staff') {
    db.staff = true;
    page = 'dashboard';
  }
  if (!id && page === 'prepare') {
    db.staff = true;
    id = 101;
  }
  if (!id && page === 'review') {
    db.staff = false;
    id = 103;
  }
  const r = find(id);
  $('#customer').setAttribute('aria-pressed', String(!db.staff));
  $('#staff').setAttribute('aria-pressed', String(db.staff));
  const current = ['quotes', 'prepare', 'review'].includes(page) ? 'quotes' : page === 'activity' ? 'activity' : 'dashboard';
  $('.side-nav').innerHTML = Object.entries({
    dashboard: 'Dashboard',
    quotes: 'Quotations',
    activity: 'Notifications'
  }).map(([k, v]) => link('<span class="material-symbols-outlined nav-icon">' + icon(v, 24) + '</span><span>' + v + '</span>', k, k === current ? 'active' : '')).join('');
  $('#message').textContent = '';
  $('#message').className = '';
  if (page === 'exit') {
    app.innerHTML = title('Choose a demo portal', 'FleetPro') + actions('<button class="btn-primary" onclick="switchPortal(false)">Customer</button><button class="btn-secondary" onclick="switchPortal(true)">Staff</button>');
    return;
  }
  if (page === 'activity') {
    app.innerHTML = title('Notifications') + panel('Activity', '<div class="activity-list">' + activity() + '</div>');
    return;
  }
  if (page === 'quotes' || page === 'requests' && !db.staff) {
    register(page === 'quotes');
    if (id === 'filter') $('#filter').focus();
    return;
  }
  if (page === 'new' && !db.staff) return requestForm();
  if (page === 'request' && r && requests().includes(r)) return requestForm(r);
  if (page === 'prepare' && db.staff && r?.quote === 'Draft') return prepare(r);
  if (page === 'review' && r && quotes().includes(r) && r.quote !== 'Draft') return review(r);
  if (page === 'bookings' || page === 'deliveries') {
    const b = page === 'bookings',
      records = b ? bookings() : id && deliveries[id] ? [deliveries[id]] : deliveries;
    app.innerHTML = title(b ? 'Bookings' : 'Deliveries') + table(b ? ['Booking ID', 'Job Type', 'Status'] : ['Delivery ID', 'Location', 'Expected Date', 'Status'], records.map(a => row([...a.slice(0, -1), status(a.at(-1))]))) + actions(link('Dashboard', 'dashboard'));
    return;
  }
  if (db.staff) staffDashboard();else customerDashboard();
}
addEventListener('hashchange', render);
render();
