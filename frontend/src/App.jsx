import { useEffect, useMemo, useState } from "react";
import { api, money, dateText, courtTypeText, statusText } from "./api";

const today = new Date().toISOString().slice(0, 10);

function AuthScreen({ onLogin }) {
  const [mode, setMode] = useState("login");
  const [form, setForm] = useState({ fullName: "", email: "", password: "" });
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  const update = (key, value) => setForm((old) => ({ ...old, [key]: value }));

  async function submit(event) {
    event.preventDefault();
    setError("");
    setBusy(true);
    try {
      const data = await api(`/auth/${mode}`, {
        method: "POST",
        body: mode === "register"
          ? form
          : { email: form.email, password: form.password }
      });
      onLogin(data);
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="auth-shell">
      <section className="auth-visual">
        <div className="brand brand-light"><span className="brand-mark">S</span> SPORTBOOK</div>
        <div className="hero-copy">
          <span className="eyebrow">SPORTS BOOKING SYSTEM</span>
          <h1>Đặt sân nhanh.<br /><em>Chơi thể thao</em><br />trọn niềm vui.</h1>
          <p>Tra cứu lịch trống, lựa chọn sân phù hợp và quản lý lịch chơi của bạn trên một nền tảng.</p>
          <div className="hero-pills"><span>⚽ Bóng đá</span><span>🏸 Cầu lông</span><span>🎾 Tennis</span></div>
        </div>
        <div className="visual-foot">Đơn giản · Minh bạch · Tiện lợi</div>
      </section>

      <section className="auth-panel">
        <div className="auth-card">
          <div className="brand"><span className="brand-mark">S</span> SPORTBOOK</div>
          <div className="auth-heading">
            <span className="eyebrow">CHÀO MỪNG BẠN</span>
            <h2>{mode === "login" ? "Đăng nhập tài khoản" : "Tạo tài khoản mới"}</h2>
            <p>{mode === "login" ? "Đăng nhập để tiếp tục đặt sân thể thao." : "Đăng ký tài khoản khách hàng miễn phí."}</p>
          </div>
          <form onSubmit={submit} className="form-stack">
            {mode === "register" && (
              <label>Họ và tên
                <input value={form.fullName} onChange={(e) => update("fullName", e.target.value)} required minLength="2" placeholder="Nguyễn Văn A" />
              </label>
            )}
            <label>Email
              <input type="email" value={form.email} onChange={(e) => update("email", e.target.value)} required placeholder="email@example.com" />
            </label>
            <label>Mật khẩu
              <input type="password" value={form.password} onChange={(e) => update("password", e.target.value)} required minLength={mode === "register" ? 8 : 1} placeholder="Nhập mật khẩu" />
            </label>
            {error && <div className="alert error">{error}</div>}
            <button className="btn primary full" disabled={busy}>{busy ? "Đang xử lý..." : mode === "login" ? "Đăng nhập" : "Tạo tài khoản"}</button>
          </form>
          <div className="switch-auth">
            {mode === "login" ? "Chưa có tài khoản?" : "Đã có tài khoản?"}
            <button onClick={() => { setMode(mode === "login" ? "register" : "login"); setError(""); }}>
              {mode === "login" ? "Đăng ký ngay" : "Đăng nhập"}
            </button>
          </div>
          <div className="demo-hint">
            <b>Tài khoản demo</b>
            <span>Khách hàng: customer@sports.local / Customer@123</span>
            <span>Quản lý: manager@sports.local / Manager@123</span>
            <span>Quản trị: admin@sports.local / Admin@123</span>
          </div>
        </div>
      </section>
    </main>
  );
}

function App() {
  const [session, setSession] = useState(() => {
    try { return JSON.parse(localStorage.getItem("sports-session") || "null"); }
    catch { return null; }
  });

  function login(data) {
    localStorage.setItem("sports-session", JSON.stringify(data));
    setSession(data);
  }

  function logout() {
    localStorage.removeItem("sports-session");
    setSession(null);
  }

  if (!session?.token) return <AuthScreen onLogin={login} />;
  return <Dashboard session={session} onLogout={logout} />;
}

function Dashboard({ session, onLogout }) {
  const { token, user } = session;
  const isManager = ["CourtManager", "Administrator"].includes(user.role);
  const isAdmin = user.role === "Administrator";
  const [tab, setTab] = useState("courts");
  const [courts, setCourts] = useState([]);
  const [bookings, setBookings] = useState([]);
  const [notifications, setNotifications] = useState([]);
  const [summary, setSummary] = useState(null);
  const [users, setUsers] = useState([]);
  const [selectedCourt, setSelectedCourt] = useState(null);
  const [selectedDate, setSelectedDate] = useState(today);
  const [slots, setSlots] = useState([]);
  const [selectedSlot, setSelectedSlot] = useState("");
  const [typeFilter, setTypeFilter] = useState("All");
  const [search, setSearch] = useState("");
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [courtForm, setCourtForm] = useState({
    id: "", name: "", type: "Football", location: "", description: "", pricePerHour: 100000, status: "ACTIVE"
  });
  const [saving, setSaving] = useState(false);
  const [timeSlots, setTimeSlots] = useState([]);
  const [blocks, setBlocks] = useState([]);
  const [slotForm, setSlotForm] = useState({ startTime: "06:00", endTime: "07:00" });
  const [blockForm, setBlockForm] = useState({ courtId: "", bookingDate: today, slotId: "", reason: "Bảo trì sân" });

  const filteredCourts = useMemo(() => courts.filter((court) =>
    (typeFilter === "All" || court.type === typeFilter) &&
    `${court.name} ${court.location}`.toLowerCase().includes(search.toLowerCase())
  ), [courts, typeFilter, search]);

  async function refresh() {
    setError("");
    try {
      const [courtData, bookingData, notificationData] = await Promise.all([
        api("/courts?includeInactive=true", { token }),
        api(isManager ? "/bookings" : "/bookings/mine", { token }),
        api("/notifications", { token })
      ]);
      setCourts(courtData);
      setBookings(bookingData);
      setNotifications(notificationData);
      if (isManager) {
        const [report, slotData, blockData] = await Promise.all([
          api("/reports/summary", { token }),
          api("/schedules/slots", { token }),
          api("/schedules/blocks", { token })
        ]);
        setSummary(report);
        setTimeSlots(slotData);
        setBlocks(blockData);
        if (!blockForm.courtId && courtData.length > 0)
          setBlockForm((old) => ({ ...old, courtId: courtData[0].id }));
      }
      if (isAdmin) setUsers(await api("/users", { token }));
    } catch (err) {
      setError(err.message);
    }
  }

  useEffect(() => { refresh(); }, [token, user.role]);

  async function loadSlots(court, date = selectedDate) {
    setSelectedCourt(court);
    setSelectedSlot("");
    setSlots([]);
    try {
      const data = await api(`/schedules/available?courtId=${court.id}&date=${date}`, { token });
      setSlots(data);
    } catch (err) { setError(err.message); }
  }

  async function chooseDate(date) {
    setSelectedDate(date);
    if (selectedCourt) await loadSlots(selectedCourt, date);
  }

  async function createBooking() {
    if (!selectedCourt || !selectedSlot) return;
    setError(""); setMessage("");
    try {
      const booking = await api("/bookings", {
        token, method: "POST",
        body: { courtId: selectedCourt.id, slotId: selectedSlot, bookingDate: selectedDate }
      });
      setMessage(`Đã giữ chỗ ${booking.code}. Bạn có 5 phút để thanh toán mô phỏng.`);
      await refresh();
      await loadSlots(selectedCourt, selectedDate);
      setTab("bookings");
    } catch (err) { setError(err.message); }
  }

  async function payBooking(id) {
    setError(""); setMessage("");
    try {
      await api(`/payments/mock/${id}/success`, { token, method: "POST" });
      setMessage("Thanh toán mô phỏng thành công. Lịch đặt đã được xác nhận.");
      await refresh();
    } catch (err) { setError(err.message); }
  }

  async function cancelBooking(id) {
    if (!window.confirm("Bạn chắc chắn muốn hủy lịch đặt này?")) return;
    try {
      await api(`/bookings/${id}/cancel`, { token, method: "POST" });
      setMessage("Đã hủy lịch đặt.");
      await refresh();
    } catch (err) { setError(err.message); }
  }

  function editCourt(court) {
    setCourtForm({
      id: court.id, name: court.name, type: court.type, location: court.location,
      description: court.description, pricePerHour: court.pricePerHour, status: court.status
    });
    setTab("manage");
  }

  async function saveCourt(event) {
    event.preventDefault(); setSaving(true); setError(""); setMessage("");
    const payload = { ...courtForm, pricePerHour: Number(courtForm.pricePerHour) };
    try {
      if (courtForm.id) {
        await api(`/courts/${courtForm.id}`, { token, method: "PUT", body: payload });
        setMessage("Đã cập nhật thông tin sân.");
      } else {
        await api("/courts", { token, method: "POST", body: payload });
        setMessage("Đã thêm sân mới.");
      }
      setCourtForm({ id: "", name: "", type: "Football", location: "", description: "", pricePerHour: 100000, status: "ACTIVE" });
      await refresh();
      setTab("manage");
    } catch (err) { setError(err.message); }
    finally { setSaving(false); }
  }

  async function deactivateCourt(id) {
    if (!window.confirm("Ngừng hoạt động sân này? Lịch sử đặt vẫn được giữ.")) return;
    try {
      await api(`/courts/${id}`, { token, method: "DELETE" });
      setMessage("Đã ngừng hoạt động sân.");
      await refresh();
    } catch (err) { setError(err.message); }
  }

  async function saveTimeSlot(event) {
    event.preventDefault();
    try {
      await api("/schedules/slots", {
        token, method: "POST",
        body: { startTime: `${slotForm.startTime}:00`, endTime: `${slotForm.endTime}:00` }
      });
      setMessage("Đã thêm khung giờ.");
      await refresh();
    } catch (err) { setError(err.message); }
  }

  async function deactivateTimeSlot(id) {
    try {
      await api(`/schedules/slots/${id}`, { token, method: "DELETE" });
      setMessage("Đã ngừng sử dụng khung giờ.");
      await refresh();
    } catch (err) { setError(err.message); }
  }

  async function createMaintenanceBlock(event) {
    event.preventDefault();
    try {
      await api("/schedules/blocks", {
        token, method: "POST",
        body: {
          courtId: blockForm.courtId,
          bookingDate: blockForm.bookingDate,
          slotId: blockForm.slotId || null,
          reason: blockForm.reason
        }
      });
      setMessage("Đã khóa sân/khung giờ theo lịch bảo trì.");
      await refresh();
    } catch (err) { setError(err.message); }
  }

  async function removeMaintenanceBlock(id) {
    try {
      await api(`/schedules/blocks/${id}`, { token, method: "DELETE" });
      setMessage("Đã mở khóa sân/khung giờ.");
      await refresh();
    } catch (err) { setError(err.message); }
  }

  const navItems = [
    ["courts", "Tìm sân"],
    ["bookings", isManager ? "Lịch đặt" : "Lịch của tôi"],
    ...(isManager ? [["manage", "Quản lý sân"], ["schedules", "Khung giờ & bảo trì"], ["reports", "Thống kê"]] : []),
    ["notifications", "Thông báo"],
    ...(isAdmin ? [["users", "Người dùng"]] : [])
  ];

  return (
    <div className="app-shell">
      <header className="topbar">
        <div className="brand"><span className="brand-mark">S</span> SPORTBOOK</div>
        <nav className="main-nav">
          {navItems.map(([key, label]) => <button key={key} className={tab === key ? "active" : ""} onClick={() => setTab(key)}>{label}</button>)}
        </nav>
        <div className="profile">
          <div className="avatar">{user.fullName?.slice(0, 1)?.toUpperCase() || "U"}</div>
          <div className="profile-info"><b>{user.fullName}</b><small>{user.role}</small></div>
          <button className="btn ghost small" onClick={onLogout}>Đăng xuất</button>
        </div>
      </header>

      <main className="page-wrap">
        <div className="welcome-row">
          <div><span className="eyebrow">SPORTS BOOKING SYSTEM</span><h1>{tab === "courts" ? "Tìm sân thể thao" : navItems.find(x => x[0] === tab)?.[1]}</h1>
            <p>Xin chào {user.fullName}. Quản lý lịch thể thao của bạn dễ dàng hơn.</p></div>
          <div className="today-chip">📅 {new Date().toLocaleDateString("vi-VN", { weekday: "long", day: "2-digit", month: "2-digit", year: "numeric" })}</div>
        </div>

        {message && <div className="alert success"><span>✓</span>{message}<button onClick={() => setMessage("")}>×</button></div>}
        {error && <div className="alert error"><span>!</span>{error}<button onClick={() => setError("")}>×</button></div>}

        {tab === "courts" && (
          <>
            <section className="search-panel">
              <div className="search-field"><span>⌕</span><input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Tìm theo tên sân hoặc địa điểm..." /></div>
              <div className="filter-group">
                {["All", "Football", "Badminton", "Tennis"].map((type) => <button key={type} className={typeFilter === type ? "selected" : ""} onClick={() => setTypeFilter(type)}>{type === "All" ? "Tất cả" : courtTypeText(type)}</button>)}
              </div>
            </section>
            <div className="section-heading"><div><h2>Danh sách sân</h2><p>{filteredCourts.length} sân phù hợp</p></div></div>
            <div className="court-grid">
              {filteredCourts.map((court, index) => (
                <article className="court-card" key={court.id}>
                  <div className={`court-art art-${court.type.toLowerCase()}`}>
                    <span className="court-type">{courtTypeText(court.type)}</span>
                    <span className="court-number">0{index + 1}</span>
                    <div className="court-lines"></div>
                  </div>
                  <div className="court-content">
                    <div className="court-title"><h3>{court.name}</h3><span className={`status-dot ${court.status === "ACTIVE" ? "on" : "off"}`}>{court.status === "ACTIVE" ? "Đang hoạt động" : "Ngừng hoạt động"}</span></div>
                    <p className="muted">⌖ {court.location || "Chưa cập nhật địa điểm"}</p>
                    <p className="description">{court.description || "Sân thể thao phục vụ nhu cầu luyện tập và thi đấu."}</p>
                    <div className="court-bottom"><div><small>Giá thuê từ</small><b>{money(court.pricePerHour)}<small>/ giờ</small></b></div>
                      <button className="btn primary" disabled={court.status !== "ACTIVE"} onClick={() => loadSlots(court)}>Chọn giờ <span>→</span></button></div>
                  </div>
                </article>
              ))}
            </div>
            {filteredCourts.length === 0 && <div className="empty-state">Không tìm thấy sân phù hợp.</div>}

            {selectedCourt && (
              <section className="availability-panel">
                <div className="section-heading"><div><span className="eyebrow">CHỌN THỜI GIAN</span><h2>{selectedCourt.name}</h2><p>Chọn ngày và khung giờ bạn muốn đặt.</p></div><button className="btn ghost" onClick={() => { setSelectedCourt(null); setSlots([]); }}>Đóng</button></div>
                <div className="date-row"><label>Ngày đặt sân <input type="date" min={today} value={selectedDate} onChange={(e) => chooseDate(e.target.value)} /></label></div>
                <div className="slot-grid">
                  {slots.map((slot) => <button key={slot.id} disabled={!slot.isAvailable} className={`slot ${selectedSlot === slot.id ? "chosen" : ""} ${!slot.isAvailable ? "busy" : ""}`} onClick={() => setSelectedSlot(slot.id)}>
                    <b>{slot.startTime} – {slot.endTime}</b><small>{slot.isAvailable ? "Còn trống" : "Đã có người giữ/đặt"}</small>
                  </button>)}
                </div>
                {slots.length === 0 && <div className="empty-state">Không có khung giờ khả dụng.</div>}
                <div className="booking-action"><div><small>Giá thuê dự kiến</small><b>{money(selectedCourt.pricePerHour)}</b></div><button className="btn primary" disabled={!selectedSlot} onClick={createBooking}>Giữ chỗ 5 phút</button></div>
              </section>
            )}
          </>
        )}

        {tab === "bookings" && (
          <section className="content-card">
            <div className="section-heading"><div><h2>{isManager ? "Quản lý lịch đặt" : "Lịch đặt của tôi"}</h2><p>Theo dõi trạng thái và xử lý các lượt đặt sân.</p></div><button className="btn outline" onClick={refresh}>↻ Làm mới</button></div>
            <div className="table-wrap"><table><thead><tr><th>Mã đặt sân</th>{isManager && <th>Khách hàng</th>}<th>Sân</th><th>Ngày</th><th>Khung giờ</th><th>Tổng tiền</th><th>Trạng thái</th><th>Thao tác</th></tr></thead>
              <tbody>{bookings.map((b) => <tr key={b.id}><td><b>{b.code}</b></td>{isManager && <td>{b.customerName}<small className="table-sub">{b.customerEmail}</small></td>}<td>{b.courtName}</td><td>{dateText(b.bookingDate)}</td><td>{b.slotText}</td><td>{money(b.totalPrice)}</td><td><span className={`badge-status ${b.status.toLowerCase()}`}>{statusText(b.status)}</span></td><td className="actions">
                {b.status === "HELD" && !isManager && <button className="btn primary tiny" onClick={() => payBooking(b.id)}>Thanh toán</button>}
                {["HELD", "CONFIRMED"].includes(b.status) && <button className="btn danger tiny" onClick={() => cancelBooking(b.id)}>Hủy</button>}
              </td></tr>)}</tbody></table>
              {bookings.length === 0 && <div className="empty-state">Chưa có lịch đặt nào.</div>}
            </div>
          </section>
        )}

        {tab === "manage" && isManager && (
          <div className="manage-layout">
            <section className="content-card">
              <div className="section-heading"><div><h2>{courtForm.id ? "Cập nhật sân" : "Thêm sân mới"}</h2><p>Quản lý thông tin và giá thuê sân.</p></div></div>
              <form className="form-grid" onSubmit={saveCourt}>
                <label>Tên sân<input required value={courtForm.name} onChange={(e) => setCourtForm({ ...courtForm, name: e.target.value })} placeholder="Ví dụ: Sân cầu lông 03" /></label>
                <label>Loại sân<select value={courtForm.type} onChange={(e) => setCourtForm({ ...courtForm, type: e.target.value })}><option value="Football">Bóng đá</option><option value="Badminton">Cầu lông</option><option value="Tennis">Tennis</option></select></label>
                <label>Địa điểm<input value={courtForm.location} onChange={(e) => setCourtForm({ ...courtForm, location: e.target.value })} /></label>
                <label>Giá thuê/giờ (VNĐ)<input type="number" min="0" required value={courtForm.pricePerHour} onChange={(e) => setCourtForm({ ...courtForm, pricePerHour: e.target.value })} /></label>
                <label className="wide">Mô tả<textarea rows="3" value={courtForm.description} onChange={(e) => setCourtForm({ ...courtForm, description: e.target.value })} /></label>
                <label>Trạng thái<select value={courtForm.status} onChange={(e) => setCourtForm({ ...courtForm, status: e.target.value })}><option value="ACTIVE">Đang hoạt động</option><option value="MAINTENANCE">Bảo trì</option><option value="INACTIVE">Ngừng hoạt động</option></select></label>
                <div className="form-buttons wide"><button className="btn primary" disabled={saving}>{saving ? "Đang lưu..." : courtForm.id ? "Lưu thay đổi" : "Thêm sân"}</button><button type="button" className="btn outline" onClick={() => setCourtForm({ id: "", name: "", type: "Football", location: "", description: "", pricePerHour: 100000, status: "ACTIVE" })}>Làm mới</button></div>
              </form>
            </section>
            <section className="content-card">
              <div className="section-heading"><div><h2>Danh sách sân</h2><p>{courts.length} sân trong hệ thống</p></div></div>
              <div className="manage-list">{courts.map((court) => <div className="manage-item" key={court.id}><div><b>{court.name}</b><small>{courtTypeText(court.type)} · {money(court.pricePerHour)}/giờ · {court.status}</small></div><div className="actions"><button className="btn outline tiny" onClick={() => editCourt(court)}>Sửa</button><button className="btn danger tiny" onClick={() => deactivateCourt(court.id)}>Ngừng</button></div></div>)}</div>
            </section>
          </div>
        )}

        {tab === "schedules" && isManager && (
          <div className="manage-layout">
            <section className="content-card">
              <div className="section-heading"><div><h2>Quản lý khung giờ</h2><p>Thêm khung giờ phục vụ đặt sân. Không cho phép khung giờ chồng lấn.</p></div></div>
              <form className="form-grid" onSubmit={saveTimeSlot}>
                <label>Giờ bắt đầu<input type="time" required value={slotForm.startTime} onChange={(e) => setSlotForm({ ...slotForm, startTime: e.target.value })} /></label>
                <label>Giờ kết thúc<input type="time" required value={slotForm.endTime} onChange={(e) => setSlotForm({ ...slotForm, endTime: e.target.value })} /></label>
                <div className="form-buttons wide"><button className="btn primary">Thêm khung giờ</button></div>
              </form>
              <div className="manage-list">
                {timeSlots.map((slot) => <div className="manage-item" key={slot.id}>
                  <div><b>{slot.startTime} – {slot.endTime}</b><small>{slot.isActive ? "Đang sử dụng" : "Đã ngừng"}</small></div>
                  {slot.isActive && <button className="btn danger tiny" onClick={() => deactivateTimeSlot(slot.id)}>Ngừng</button>}
                </div>)}
              </div>
            </section>
            <section className="content-card">
              <div className="section-heading"><div><h2>Khóa sân / khung giờ bảo trì</h2><p>Để trống khung giờ nếu muốn khóa toàn bộ sân trong ngày.</p></div></div>
              <form className="form-grid" onSubmit={createMaintenanceBlock}>
                <label className="wide">Sân<select required value={blockForm.courtId} onChange={(e) => setBlockForm({ ...blockForm, courtId: e.target.value })}>
                  <option value="">Chọn sân</option>{courts.map((court) => <option key={court.id} value={court.id}>{court.name}</option>)}
                </select></label>
                <label>Ngày bảo trì<input type="date" min={today} required value={blockForm.bookingDate} onChange={(e) => setBlockForm({ ...blockForm, bookingDate: e.target.value })} /></label>
                <label>Khung giờ<select value={blockForm.slotId} onChange={(e) => setBlockForm({ ...blockForm, slotId: e.target.value })}>
                  <option value="">Cả ngày</option>{timeSlots.filter((slot) => slot.isActive).map((slot) => <option key={slot.id} value={slot.id}>{slot.startTime} – {slot.endTime}</option>)}
                </select></label>
                <label className="wide">Lý do<input required value={blockForm.reason} onChange={(e) => setBlockForm({ ...blockForm, reason: e.target.value })} /></label>
                <div className="form-buttons wide"><button className="btn primary">Tạo lịch khóa</button></div>
              </form>
              <div className="manage-list">
                {blocks.map((block) => <div className="manage-item" key={block.id}>
                  <div><b>{block.courtName} · {dateText(block.bookingDate)}</b><small>{block.slotId ? "Một khung giờ" : "Khóa cả ngày"} · {block.reason}</small></div>
                  <button className="btn outline tiny" onClick={() => removeMaintenanceBlock(block.id)}>Mở khóa</button>
                </div>)}
                {blocks.length === 0 && <div className="empty-state">Chưa có lịch bảo trì.</div>}
              </div>
            </section>
          </div>
        )}

        {tab === "reports" && isManager && (
          <section className="content-card">
            <div className="section-heading"><div><h2>Tổng quan hoạt động</h2><p>Số liệu tổng hợp từ dữ liệu đặt sân.</p></div><button className="btn outline" onClick={refresh}>↻ Cập nhật</button></div>
            <div className="stats-grid">
              <Stat label="Tổng số sân" value={summary?.totalCourts ?? 0} note={`${summary?.activeCourts ?? 0} sân đang hoạt động`} />
              <Stat label="Tổng lượt đặt" value={summary?.totalBookings ?? 0} note="Tất cả trạng thái" />
              <Stat label="Đã xác nhận" value={summary?.confirmedBookings ?? 0} note={`${summary?.heldBookings ?? 0} lượt đang giữ chỗ`} />
              <Stat label="Doanh thu ghi nhận" value={money(summary?.revenue ?? 0)} note="Giao dịch mô phỏng thành công" />
            </div>
            <div className="note-box">Lưu ý: doanh thu trong bản demo được tính từ các giao dịch thanh toán mô phỏng thành công, chưa kết nối cổng thanh toán thật.</div>
          </section>
        )}

        {tab === "notifications" && (
          <section className="content-card">
            <div className="section-heading"><div><h2>Thông báo</h2><p>Thông tin xác nhận, hủy và trạng thái lịch đặt.</p></div><button className="btn outline" onClick={refresh}>↻ Làm mới</button></div>
            <div className="notification-list">{notifications.map((n) => <div className={`notification-item ${n.isRead ? "read" : ""}`} key={n.id}><span className="notification-icon">✦</span><div><b>{n.title}</b><p>{n.message}</p><small>{new Date(n.createdAt).toLocaleString("vi-VN")}</small></div></div>)}
              {notifications.length === 0 && <div className="empty-state">Bạn chưa có thông báo.</div>}
            </div>
          </section>
        )}

        {tab === "users" && isAdmin && (
          <section className="content-card">
            <div className="section-heading"><div><h2>Quản lý người dùng</h2><p>Danh sách tài khoản và vai trò trong hệ thống.</p></div></div>
            <div className="table-wrap"><table><thead><tr><th>Họ tên</th><th>Email</th><th>Vai trò</th></tr></thead><tbody>{users.map((u) => <tr key={u.id}><td>{u.fullName}</td><td>{u.email}</td><td><span className="badge-status confirmed">{u.role}</span></td></tr>)}</tbody></table></div>
          </section>
        )}

        <footer className="footer">SPORTBOOK · Hệ thống đặt lịch sân thể thao <span>Phiên bản demo học phần</span></footer>
      </main>
    </div>
  );
}

function Stat({ label, value, note }) {
  return <div className="stat-card"><small>{label}</small><strong>{value}</strong><span>{note}</span></div>;
}

export default App;
