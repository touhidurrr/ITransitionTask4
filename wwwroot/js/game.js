function formatDate(ms) {
  const date = new Date(Number(ms));
  if (Number.isNaN(date.getTime())) return null;
  return date.toLocaleDateString("en-US", {
    month: "long",
    day: "numeric",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit",
    second: "2-digit",
    hour12: false,
  });
}

for (const el of document.querySelectorAll("time[data-timestamp]")) {
  const formatted = formatDate(el.dataset.timestamp);
  if (formatted) el.textContent = formatted;
}

const form = document.getElementById("movesForm");
const list = document.getElementById("movesList");
const movesInput = document.getElementById("movesJson");

if (form && list && movesInput) {
  const moves = JSON.parse(form.dataset.initialMoves);
  let dragIndex = null;

  const save = (next) => {
    movesInput.value = JSON.stringify(next);
    form.requestSubmit();
  };

  list.addEventListener("change", (e) => {
    const chip = e.target.closest(".move-chip");
    if (!chip || !e.target.classList.contains("move-input")) return;
    const i = Number(chip.dataset.index);
    const val = e.target.value.trim();
    if (val === moves[i]) return;
    const next = [...moves];
    next[i] = val;
    save(next);
  });

  list.addEventListener("dragstart", (e) => {
    const chip = e.target.closest(".move-chip");
    if (!chip || document.activeElement?.classList.contains("move-input"))
      return e.preventDefault();
    dragIndex = Number(chip.dataset.index);
    chip.classList.add("dragging");
  });

  list.addEventListener("dragend", () => {
    dragIndex = null;
    list
      .querySelectorAll(".dragging, .drag-over")
      .forEach((el) => el.classList.remove("dragging", "drag-over"));
  });

  list.addEventListener("dragover", (e) => {
    const chip = e.target.closest(".move-chip");
    if (!chip) return;
    e.preventDefault();
    list
      .querySelectorAll(".drag-over")
      .forEach((el) => el.classList.remove("drag-over"));
    if (Number(chip.dataset.index) !== dragIndex)
      chip.classList.add("drag-over");
  });

  list.addEventListener("drop", (e) => {
    const chip = e.target.closest(".move-chip");
    if (!chip || dragIndex === null) return;
    e.preventDefault();
    const to = Number(chip.dataset.index);
    if (to === dragIndex) return;
    const next = [...moves];
    next.splice(to, 0, next.splice(dragIndex, 1)[0]);
    save(next);
  });
}
