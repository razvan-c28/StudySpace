const store = {
  spaces: [],
  availability: {},
  reservations: []
};

const $ = (sel) => document.querySelector(sel);

function formatDate(d) {
  const y = d.getFullYear();
  const m = String(d.getMonth() + 1).padStart(2, "0");
  const day = String(d.getDate()).padStart(2, "0");
  return `${y}-${m}-${day}`;
}

function formatHour(h) {
  return `${String(h).padStart(2, "0")}:00`;
}

// populate hour dropdowns (08:00 to 22:00) and default to 2 days ahead, 10:00 to 12:00
function initDateAndHours() {
  const startSel = $("#start-hour");
  const endSel = $("#end-hour");

  for (let h = 8; h <= 21; h++) {
    const opt = document.createElement("option");
    opt.value = String(h);
    opt.textContent = formatHour(h);
    startSel.appendChild(opt);
  }
  for (let h = 9; h <= 22; h++) {
    const opt = document.createElement("option");
    opt.value = String(h);
    opt.textContent = formatHour(h);
    endSel.appendChild(opt);
  }

  const target = new Date();
  target.setDate(target.getDate() + 2);
  $("#booking-date").value = formatDate(target);
  startSel.value = "10";
  endSel.value = "12";
}

function showFormError(msg) {
  const err = $("#form-error");
  const ok = $("#form-success");
  ok.classList.add("hidden");
  if (!msg) {
    err.classList.add("hidden");
    err.textContent = "";
    return;
  }
  err.textContent = msg;
  err.classList.remove("hidden");
}

function showFormSuccess(msg) {
  const err = $("#form-error");
  const ok = $("#form-success");
  err.classList.add("hidden");
  ok.textContent = msg;
  ok.classList.remove("hidden");
}

function showListStatus(msg, type = "info") {
  const el = $("#list-status");
  if (!msg) {
    el.classList.add("hidden");
    el.textContent = "";
    return;
  }
  el.className = `alert alert-${type}`;
  el.textContent = msg;
}

function renderSpaces() {
  const list = $("#spaces-list");
  const select = $("#space-select");
  const filter = $("#filter-space");
  const chosenId = Number(select.value);

  list.innerHTML = "";

  if (select.options.length <= 1) {
    store.spaces.forEach((s) => {
      const o1 = document.createElement("option");
      o1.value = s.id;
      o1.textContent = `${s.name} (${s.hourlyRate} RON/h, max ${s.capacity} seats)`;
      select.appendChild(o1);

      const o2 = document.createElement("option");
      o2.value = s.id;
      o2.textContent = s.name;
      filter.appendChild(o2);
    });
  }

  store.spaces.forEach((s) => {
    const cat = s.category.toLowerCase();
    const free = store.availability[s.id];
    let availTag = "";
    if (typeof free === "boolean") {
      availTag = free
        ? `<span class="slot-pill slot-free" data-testid="space-avail-${s.id}">Free</span>`
        : `<span class="slot-pill slot-busy" data-testid="space-avail-${s.id}">Reserved</span>`;
    }

    const card = document.createElement("div");
    card.className = `space-card cat-${cat}${s.id === chosenId ? " selected" : ""}`;
    card.dataset.spaceId = s.id;
    card.innerHTML = `
      <div>
        <div class="space-title-row">
          <h3>${s.name}</h3>
          <span class="cat-badge cat-badge-${cat}">${s.category}</span>
          ${availTag}
        </div>
        <p class="space-note">${s.equipmentNote} &middot; Up to ${s.capacity} seats</p>
      </div>
      <div class="space-rate">
        <strong>${s.hourlyRate} RON / h</strong>
        <button type="button" class="btn btn-outline btn-xs pick-space-btn">Select</button>
      </div>
    `;
    card.querySelector(".pick-space-btn").addEventListener("click", () => {
      select.value = String(s.id);
      renderSpaces();
    });
    list.appendChild(card);
  });
}

function renderEstimate(est) {
  const box = $("#estimate-box");
  if (!est) {
    box.classList.add("hidden");
    return;
  }
  $("[data-testid=est-duration]").textContent = `${est.durationHours} ${est.durationHours === 1 ? "hour" : "hours"}`;
  $("[data-testid=est-room]").textContent = `${est.roomFee} RON`;
  $("[data-testid=est-equipment]").textContent = `${est.equipmentFee} RON`;
  $("[data-testid=est-discount]").textContent = est.discountAmount > 0
    ? `-${est.discountAmount} RON (${est.discountLabel})`
    : "0 RON";
  $("[data-testid=est-total]").textContent = `${est.totalFee} RON`;
  box.classList.remove("hidden");
}

function renderReservations() {
  const list = $("#reservations-list");
  const count = $("#reservations-count");

  count.textContent = `${store.reservations.length} ${store.reservations.length === 1 ? "session" : "sessions"}`;
  list.innerHTML = "";

  if (store.reservations.length === 0) {
    const empty = document.createElement("div");
    empty.className = "empty-box";
    empty.textContent = "No study sessions scheduled yet.";
    list.appendChild(empty);
    return;
  }

  store.reservations.forEach((r) => {
    const card = document.createElement("article");
    card.className = `res-card${r.status === "Cancelled" ? " cancelled" : ""}`;
    card.dataset.testid = "reservation-card";
    card.dataset.reservationId = r.id;

    const statusClass = r.status === "Active" ? "status-active" : "status-cancelled";
    const cancelDetails = r.status === "Cancelled"
      ? `<p class="res-meta">Cancelled &middot; Penalty: ${r.penaltyFee} RON &middot; Refund: ${r.refundAmount} RON</p>`
      : "";
    const discountPart = r.discountLabel ? ` &middot; ${r.discountLabel}` : "";
    const kitPart = r.includeEquipmentKit ? " &middot; Equipment kit" : "";

    card.innerHTML = `
      <div class="res-top">
        <span class="res-code">${r.code}</span>
        <span class="status-pill ${statusClass}">${r.status}</span>
      </div>
      <p class="res-meta"><strong>${r.roomName}</strong></p>
      <p class="res-meta">${r.studentName} (${r.studentEmail}) &middot; ${r.attendees} ${r.attendees === 1 ? "seat" : "seats"}</p>
      <p class="res-meta">${r.bookingDate} &middot; ${formatHour(r.startHour)} - ${formatHour(r.endHour)} (${r.durationHours}h)${kitPart}${discountPart}</p>
      ${cancelDetails}
      <div class="res-bottom">
        <strong>Total: ${r.totalFee} RON</strong>
        ${r.status === "Active" ? `<button type="button" class="btn btn-cancel cancel-res-btn" aria-label="Cancel ${r.code}">Cancel session</button>` : ""}
      </div>
    `;

    const cancelBtn = card.querySelector(".cancel-res-btn");
    if (cancelBtn) {
      cancelBtn.addEventListener("click", () => handleCancel(r));
    }

    list.appendChild(card);
  });
}

async function loadSpaces() {
  try {
    const res = await fetch("/api/spaces");
    if (!res.ok) throw new Error("Failed");
    store.spaces = await res.json();
    await loadAvailability();
  } catch {
    showFormError("Could not load study rooms from server.");
  }
}

// checks which rooms are free for the chosen date and hourly interval
async function loadAvailability() {
  const date = $("#booking-date").value;
  const startHour = Number($("#start-hour").value);
  const endHour = Number($("#end-hour").value);
  const hint = $("#slot-label");

  if (!date || endHour <= startHour) {
    store.availability = {};
    hint.textContent = "Choose a valid time slot";
    renderSpaces();
    return;
  }

  try {
    const params = new URLSearchParams({ date, startHour: String(startHour), endHour: String(endHour) });
    const res = await fetch(`/api/spaces/availability?${params}`);
    if (!res.ok) {
      store.availability = {};
      renderSpaces();
      return;
    }
    const items = await res.json();
    store.availability = {};
    items.forEach((item) => {
      store.availability[item.room.id] = item.isFree;
    });
    hint.textContent = `${date} (${formatHour(startHour)} - ${formatHour(endHour)})`;
    renderSpaces();
  } catch {
    store.availability = {};
    renderSpaces();
  }
}

async function loadOverview() {
  try {
    const res = await fetch("/api/overview");
    if (!res.ok) return;
    const data = await res.json();
    $("[data-testid=stat-active]").textContent = String(data.activeCount);
    $("[data-testid=stat-hours]").textContent = `${data.activeHoursBooked} h`;
    $("[data-testid=stat-cancelled]").textContent = String(data.cancelledCount);
    $("[data-testid=stat-revenue]").textContent = `${data.activeRevenue} RON`;
  } catch {
    // non-blocking stats refresh
  }
}

// keepBanner preserves the cancellation confirmation message after reloading reservations
async function loadReservations(keepBanner = false) {
  const roomId = $("#filter-space").value;
  const status = $("#filter-status").value;
  const params = new URLSearchParams();
  if (roomId) params.set("roomId", roomId);
  if (status) params.set("status", status);

  if (!keepBanner) {
    showListStatus("Loading scheduled sessions...", "info");
  }
  try {
    const url = params.toString() ? `/api/reservations?${params}` : "/api/reservations";
    const res = await fetch(url);
    if (!res.ok) throw new Error(`HTTP ${res.status}`);
    store.reservations = await res.json();
    if (!keepBanner) {
      showListStatus("");
    }
    renderReservations();
  } catch {
    store.reservations = [];
    renderReservations();
    showListStatus("Unable to load sessions. Please try again later.", "error");
  }
}

async function handleEstimate() {
  showFormError("");
  const roomId = $("#space-select").value;
  if (!roomId) {
    renderEstimate(null);
    showFormError("Please select a study room first.");
    return;
  }

  const params = new URLSearchParams({
    roomId,
    date: $("#booking-date").value,
    startHour: $("#start-hour").value,
    endHour: $("#end-hour").value,
    attendees: $("#attendees").value,
    includeEquipmentKit: String($("#equipment-kit").checked),
    isStudent: String($("#is-student").checked)
  });
  const voucher = $("#voucher-code").value.trim();
  if (voucher) params.set("voucherCode", voucher);

  try {
    const res = await fetch(`/api/estimate?${params}`);
    const data = await res.json();
    if (!res.ok) {
      renderEstimate(null);
      showFormError(data.error || "Could not estimate fee.");
      return;
    }
    renderEstimate(data);
  } catch {
    renderEstimate(null);
    showFormError("Server error while estimating fee.");
  }
}

async function handleSubmit(e) {
  e.preventDefault();
  showFormError("");

  const roomId = Number($("#space-select").value);
  if (!roomId) {
    showFormError("Please select a study room.");
    return;
  }

  const payload = {
    roomId,
    studentName: $("#student-name").value,
    studentEmail: $("#student-email").value,
    bookingDate: $("#booking-date").value,
    startHour: Number($("#start-hour").value),
    endHour: Number($("#end-hour").value),
    attendees: Number($("#attendees").value),
    includeEquipmentKit: $("#equipment-kit").checked,
    isStudent: $("#is-student").checked,
    voucherCode: $("#voucher-code").value.trim() || null
  };

  try {
    const res = await fetch("/api/reservations", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload)
    });
    const data = await res.json();
    if (!res.ok) {
      showFormError(data.error || "Reservation failed.");
      return;
    }

    showFormSuccess(`Reservation ${data.code} confirmed! Total: ${data.totalFee} RON.`);
    renderEstimate(null);
    $("#student-name").value = "";
    $("#student-email").value = "";
    $("#voucher-code").value = "";
    $("#equipment-kit").checked = false;
    $("#is-student").checked = false;
    await Promise.all([loadReservations(), loadAvailability(), loadOverview()]);
  } catch {
    showFormError("Network error while saving reservation.");
  }
}

async function handleCancel(reservation) {
  // confirm with the user via browser dialog before cancelling the session
  const ok = confirm(`Cancel study session ${reservation.code}?`);
  if (!ok) return;

  try {
    const res = await fetch(`/api/reservations/${reservation.id}/cancel`, { method: "POST" });
    const data = await res.json();
    if (!res.ok) {
      showListStatus(data.error || "Could not cancel session.", "error");
      return;
    }
    showListStatus(
      `Session ${data.code} cancelled. Penalty: ${data.penaltyFee} RON, Refund: ${data.refundAmount} RON.`,
      "success"
    );
    await Promise.all([loadReservations(true), loadAvailability(), loadOverview()]);
  } catch {
    showListStatus("Network error while cancelling session.", "error");
  }
}

document.addEventListener("DOMContentLoaded", async () => {
  initDateAndHours();
  $("#space-select").addEventListener("change", renderSpaces);
  $("#booking-date").addEventListener("change", loadAvailability);
  $("#start-hour").addEventListener("change", loadAvailability);
  $("#end-hour").addEventListener("change", loadAvailability);
  $("#estimate-btn").addEventListener("click", handleEstimate);
  $("#reservation-form").addEventListener("submit", handleSubmit);
  $("#filter-space").addEventListener("change", () => loadReservations());
  $("#filter-status").addEventListener("change", () => loadReservations());

  await loadSpaces();
  await Promise.all([loadReservations(), loadOverview()]);
});
