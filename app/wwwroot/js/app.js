// app.js — вебінтерфейс бібліотеки поверх REST API
const $ = id => document.getElementById(id);

async function api(url, options = {}) {
    const response = await fetch(url, {
        headers: { "Content-Type": "application/json" },
        ...options
    });
    if (response.status === 204) return null;
    const body = await response.json().catch(() => null);
    if (!response.ok) {
        const errors = body?.errors ? Object.values(body.errors).flat().join(" ") : "";
        throw new Error(body?.detail || errors || body?.title || `Помилка ${response.status}`);
    }
    return body;
}

const date = value => value ? value.split("-").reverse().join(".") : "";
const money = value => Number(value ?? 0).toFixed(2);
const escape = value => String(value ?? "").replace(/[&<>"]/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" })[c]);

function fill(tbody, rows, columns, empty = "Немає даних") {
    tbody.innerHTML = rows.length
        ? rows.map(columns).join("")
        : `<tr><td class="empty" colspan="20">${empty}</td></tr>`;
}

function debounce(fn, ms = 300) {
    let timer;
    return () => { clearTimeout(timer); timer = setTimeout(fn, ms); };
}

function showTab(name) {
    document.querySelectorAll("nav button").forEach(b => b.classList.toggle("active", b.dataset.tab === name));
    document.querySelectorAll(".tab").forEach(t => t.classList.toggle("active", t.id === name));
    return ({ catalog: loadCatalog, readers: loadReaders, loans: loadLoans, reports: loadReports })[name]();
}

async function loadGenres() {
    const genres = await api("/api/genres");
    $("catalog-genre").innerHTML += genres.map(g => `<option>${escape(g.name)}</option>`).join("");
}

async function loadCatalog() {
    const params = new URLSearchParams({
        search: $("catalog-search").value,
        genre: $("catalog-genre").value,
        availableOnly: $("catalog-available").checked
    });
    const books = await api(`/api/books?${params}`);
    fill($("catalog-rows"), books, b => `
        <tr>
            <td>${escape(b.title)}</td><td>${escape(b.authors)}</td><td>${escape(b.genre)}</td>
            <td class="num">${b.publishYear ?? ""}</td>
            <td class="num">${b.availableCopies} з ${b.totalCopies}</td>
            <td class="fit"><button class="small" data-issue="${b.bookId}" ${b.isAvailable ? "" : "disabled"}>Видати</button></td>
        </tr>`, "Книг не знайдено");
}

async function loadReaders() {
    const params = new URLSearchParams({ search: $("readers-search").value });
    if ($("readers-blocked").checked) params.set("blocked", "true");
    const readers = await api(`/api/readers?${params}`);
    fill($("readers-rows"), readers, r => `
        <tr class="clickable" data-reader="${r.readerId}">
            <td>${r.cardNumber}</td><td>${escape(r.lastName)} ${escape(r.firstName)}</td><td>${escape(r.phone)}</td>
            <td class="num">${r.activeLoans}</td><td class="num">${money(r.debt)}</td>
            <td class="fit">${r.isBlocked ? '<span class="badge blocked">заблокований</span>' : '<span class="badge active">активний</span>'}</td>
        </tr>`, "Читачів не знайдено");
}

async function showReader(id, row) {
    document.querySelectorAll("#readers-rows tr").forEach(r => r.classList.toggle("selected", r === row));
    const [reader, loans] = await Promise.all([api(`/api/readers/${id}`), api(`/api/readers/${id}/loans`)]);
    $("reader-card").classList.remove("hidden");
    $("reader-card").innerHTML = `
        <h2>${reader.cardNumber} · ${escape(reader.lastName)} ${escape(reader.firstName)} ${escape(reader.middleName)}</h2>
        <p>Зареєстровано ${date(reader.registeredAt)} · e-mail: ${escape(reader.email)} · борг: ${money(reader.debt)} грн</p>
        <table>
            <thead><tr><th>Книга</th><th>Видано</th><th>Повернути до</th><th>Повернено</th><th class="num">Штраф, грн</th></tr></thead>
            <tbody>${loans.map(l => `
                <tr><td>${escape(l.bookTitle)}</td><td>${date(l.issuedAt)}</td><td>${date(l.dueDate)}</td>
                <td>${l.returnedAt ? date(l.returnedAt) : "на руках"}</td><td class="num">${money(l.fineAmount)}</td></tr>`).join("")}
            </tbody>
        </table>`;
}

async function loadIssueForm() {
    const [readers, books, librarians] = await Promise.all([
        api("/api/readers?blocked=false"),
        api("/api/books?availableOnly=true"),
        api("/api/librarians?activeOnly=true")
    ]);
    const keep = (select, html) => { const value = select.value; select.innerHTML = html; if (value) select.value = value; };
    keep($("issue-reader"), readers.map(r => `<option value="${r.readerId}">${r.cardNumber} · ${escape(r.lastName)} ${escape(r.firstName)}</option>`).join(""));
    keep($("issue-book"), books.map(b => `<option value="${b.bookId}">${escape(b.title)}</option>`).join(""));
    keep($("issue-librarian"), librarians.map(l => `<option value="${l.librarianId}">${escape(l.lastName)} ${escape(l.firstName)}</option>`).join(""));
}

async function loadLoans() {
    await loadIssueForm();
    const [active, returned] = await Promise.all([api("/api/loans/active"), api("/api/loans?status=Returned")]);
    fill($("active-rows"), active, l => `
        <tr class="${l.daysOverdue > 0 ? "overdue" : ""}">
            <td>${l.loanId}</td><td>${l.cardNumber}</td><td>${escape(l.readerName)}</td><td>${escape(l.bookTitle)}</td>
            <td>${date(l.issuedAt)}</td><td>${date(l.dueDate)}</td>
            <td class="num">${l.daysOverdue}</td><td class="num">${money(l.currentFine)}</td>
            <td class="fit"><button class="small" data-return="${l.loanId}">Повернути</button></td>
        </tr>`, "Усі книги повернено");
    const unpaid = returned.filter(l => l.fineAmount > 0 && !l.finePaid);
    fill($("fines-rows"), unpaid, l => `
        <tr>
            <td>${l.loanId}</td><td>${l.cardNumber}</td><td>${escape(l.readerName)}</td><td>${escape(l.bookTitle)}</td>
            <td>${date(l.returnedAt)}</td><td class="num">${money(l.fineAmount)}</td>
            <td class="fit"><button class="small" data-pay="${l.loanId}">Сплатити</button></td>
        </tr>`, "Несплачених штрафів немає");
}

function message(text, ok) {
    $("issue-message").textContent = text;
    $("issue-message").className = `message ${ok ? "success" : "error"}`;
}

async function issueBook(event) {
    event.preventDefault();
    try {
        const loan = await api("/api/loans/issue", {
            method: "POST",
            body: JSON.stringify({
                readerId: +$("issue-reader").value,
                bookId: +$("issue-book").value,
                librarianId: +$("issue-librarian").value,
                days: +$("issue-days").value
            })
        });
        message(`Видачу №${loan.loanId} оформлено: «${loan.bookTitle}», повернути до ${date(loan.dueDate)}`, true);
        await loadLoans();
    } catch (error) {
        message(error.message, false);
    }
}

async function returnBook(id) {
    try {
        const result = await api(`/api/loans/${id}/return`, { method: "POST" });
        message(result.fine > 0 ? `Книгу повернено, нараховано штраф ${money(result.fine)} грн` : "Книгу повернено вчасно", true);
        await loadLoans();
    } catch (error) {
        message(error.message, false);
    }
}

async function payFine(id) {
    try {
        await api(`/api/loans/${id}/pay-fine`, { method: "POST" });
        message(`Штраф за видачею №${id} сплачено`, true);
        await loadLoans();
    } catch (error) {
        message(error.message, false);
    }
}

async function loadReports() {
    const [popular, genres, debtors, librarians] = await Promise.all([
        api("/api/reports/popular-books?top=10"),
        api("/api/reports/genres"),
        api("/api/reports/debtors"),
        api("/api/reports/librarians?days=90")
    ]);
    fill($("report-popular"), popular, p => `<tr><td>${escape(p.title)}</td><td class="num">${p.loansCount}</td></tr>`);
    fill($("report-genres"), genres, g => `<tr><td>${escape(g.genre)}</td><td class="num">${g.booksCount}</td><td class="num">${g.loansCount}</td></tr>`);
    fill($("report-debtors"), debtors, d => `<tr><td>${d.cardNumber}</td><td>${escape(d.readerName)}</td><td class="num">${d.activeLoans}</td><td class="num">${money(d.debt)}</td></tr>`, "Боржників немає");
    fill($("report-librarians"), librarians, l => `<tr><td>${escape(l.librarian)}</td><td>${escape(l.position)}</td><td class="num">${l.issued}</td></tr>`);
}

document.querySelectorAll("nav button").forEach(b => b.addEventListener("click", () => showTab(b.dataset.tab)));
$("catalog-search").addEventListener("input", debounce(loadCatalog));
$("catalog-genre").addEventListener("change", loadCatalog);
$("catalog-available").addEventListener("change", loadCatalog);
$("readers-search").addEventListener("input", debounce(loadReaders));
$("readers-blocked").addEventListener("change", loadReaders);
$("issue-form").addEventListener("submit", issueBook);

document.addEventListener("click", event => {
    const target = event.target;
    if (target.dataset.issue) {
        showTab("loans").then(() => { $("issue-book").value = target.dataset.issue; });
    }
    if (target.dataset.return) returnBook(target.dataset.return);
    if (target.dataset.pay) payFine(target.dataset.pay);
    const row = target.closest("tr[data-reader]");
    if (row) showReader(row.dataset.reader, row);
});

loadGenres().then(loadCatalog);
