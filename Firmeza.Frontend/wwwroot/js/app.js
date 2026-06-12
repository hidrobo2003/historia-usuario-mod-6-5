const CONFIG = window.__FIRMEZA_CONFIG__ ?? { apiBaseUrl: "http://localhost:5101" };
const TAX_RATE = 0.19;
const STORAGE_AUTH_KEY = "firmeza.client.auth";
const STORAGE_CART_KEY = "firmeza.client.cart";
const CLIENT_ROLES = new Set(["Cliente", "Client"]);

const currencyFormatter = new Intl.NumberFormat("es-CO", {
  style: "currency",
  currency: "COP",
  minimumFractionDigits: 0,
  maximumFractionDigits: 2
});

const els = Object.fromEntries(
  [
    "messageArea",
    "authSection",
    "shopSection",
    "loginTabButton",
    "registerTabButton",
    "loginForm",
    "registerForm",
    "loginEmail",
    "loginPassword",
    "registerFullName",
    "registerDocumentNumber",
    "registerPhone",
    "registerBusinessName",
    "registerEmail",
    "registerPassword",
    "sessionBadge",
    "logoutButton",
    "productsGrid",
    "searchForm",
    "searchInput",
    "cartItems",
    "subtotalValue",
    "taxValue",
    "totalValue",
    "checkoutButton",
    "clearCartButton",
    "receiptArea"
  ].map((id) => [id, document.getElementById(id)])
);

const state = {
  auth: loadAuth(),
  products: [],
  cart: loadCart(),
  activeTab: "login",
  expiryTimer: null
};

function apiUrl(path) {
  const baseUrl = String(CONFIG.apiBaseUrl ?? "").replace(/\/$/, "");
  const normalizedPath = path.startsWith("/") ? path : `/${path}`;
  return `${baseUrl}${normalizedPath}`;
}

function formatMoney(value) {
  return currencyFormatter.format(Number(value ?? 0));
}

function showMessage(message, variant = "info") {
  if (!message) {
    els.messageArea.innerHTML = "";
    return;
  }

  const alertClass = {
    success: "alert-success",
    warning: "alert-warning",
    danger: "alert-danger",
    info: "alert-primary"
  }[variant] ?? "alert-primary";

  els.messageArea.innerHTML = `
    <div class="alert ${alertClass} alert-dismissible fade show" role="alert">
      ${escapeHtml(message)}
      <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Cerrar"></button>
    </div>
  `;
}

function escapeHtml(value) {
  return String(value ?? "")
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;")
    .replaceAll("'", "&#39;");
}

function loadAuth() {
  try {
    const raw = localStorage.getItem(STORAGE_AUTH_KEY);
    if (!raw) {
      return null;
    }

    const auth = JSON.parse(raw);
    return auth && typeof auth === "object" ? auth : null;
  } catch {
    return null;
  }
}

function saveAuth(auth) {
  localStorage.setItem(STORAGE_AUTH_KEY, JSON.stringify(auth));
}

function clearAuth({ silent = false } = {}) {
  localStorage.removeItem(STORAGE_AUTH_KEY);
  state.auth = null;
  state.products = [];
  stopAuthTimer();
  renderSession();
  renderViews();
  renderProducts();
  renderCart();
  if (!silent) {
    showMessage("La sesión se cerró correctamente.", "info");
  }
}

function loadCart() {
  try {
    const raw = localStorage.getItem(STORAGE_CART_KEY);
    if (!raw) {
      return [];
    }

    const cart = JSON.parse(raw);
    return Array.isArray(cart) ? cart : [];
  } catch {
    return [];
  }
}

function saveCart() {
  localStorage.setItem(STORAGE_CART_KEY, JSON.stringify(state.cart));
}

function isExpired(auth) {
  if (!auth?.expiresAtUtc) {
    return true;
  }

  return new Date(auth.expiresAtUtc).getTime() <= Date.now();
}

function isClientAuth(auth) {
  return Boolean(auth?.roles?.some((role) => CLIENT_ROLES.has(role)));
}

function getValidAuth() {
  if (!state.auth) {
    return null;
  }

  if (isExpired(state.auth)) {
    clearAuth({ silent: true });
    showMessage("La sesión expiró. Inicia sesión otra vez.", "warning");
    return null;
  }

  return state.auth;
}

function stopAuthTimer() {
  if (state.expiryTimer) {
    clearTimeout(state.expiryTimer);
    state.expiryTimer = null;
  }
}

function startAuthTimer(auth) {
  stopAuthTimer();
  const expiresAt = new Date(auth.expiresAtUtc).getTime();
  const ms = Math.max(0, expiresAt - Date.now());
  if (ms > 0 && Number.isFinite(ms)) {
    state.expiryTimer = setTimeout(() => {
      clearAuth({ silent: true });
      showMessage("La sesión expiró. Inicia sesión otra vez.", "warning");
    }, ms);
  }
}

function storeAuth(response) {
  const auth = {
    accessToken: response.accessToken ?? "",
    expiresAtUtc: response.expiresAtUtc ?? new Date(0).toISOString(),
    userId: response.userId ?? "",
    customerId: Number(response.customerId ?? 0),
    email: response.email ?? "",
    fullName: response.fullName ?? response.email ?? "",
    roles: Array.isArray(response.roles) ? response.roles : []
  };

  if (!auth.accessToken || !isClientAuth(auth)) {
    throw new Error("La cuenta autenticada no tiene rol de cliente.");
  }

  state.auth = auth;
  saveAuth(auth);
  startAuthTimer(auth);
  renderSession();
  renderViews();
  return auth;
}

async function apiFetch(path, options = {}) {
  const auth = getValidAuth();
  const headers = new Headers(options.headers ?? {});

  if (!(options.body instanceof FormData) && options.body != null && !headers.has("Content-Type")) {
    headers.set("Content-Type", "application/json");
  }

  if (auth?.accessToken) {
    headers.set("Authorization", `Bearer ${auth.accessToken}`);
  }

  const response = await fetch(apiUrl(path), {
    ...options,
    headers
  });

  if (response.status === 401) {
    clearAuth({ silent: true });
    showMessage("La sesión no es válida. Vuelve a iniciar sesión.", "warning");
    throw new Error("No autorizado.");
  }

  if (!response.ok) {
    throw new Error(await readApiError(response));
  }

  if (response.status === 204) {
    return null;
  }

  const contentType = response.headers.get("content-type") ?? "";
  if (contentType.includes("application/json")) {
    return response.json();
  }

  return response.text();
}

async function readApiError(response) {
  const text = (await response.text()).trim();
  if (!text) {
    return `Error HTTP ${response.status}`;
  }

  try {
    const payload = JSON.parse(text);
    if (typeof payload?.message === "string" && payload.message.trim()) {
      return payload.message;
    }

    if (Array.isArray(payload?.errors) && payload.errors.length > 0) {
      return payload.errors.join(" ");
    }
  } catch {
    // Not JSON, fall through to text.
  }

  return text;
}

function renderSession() {
  const auth = getValidAuth();
  if (!auth) {
    els.sessionBadge.classList.add("d-none");
    els.logoutButton.classList.add("d-none");
    return;
  }

  const name = auth.fullName?.trim() || auth.email;
  els.sessionBadge.textContent = `${name}`;
  els.sessionBadge.classList.remove("d-none");
  els.logoutButton.classList.remove("d-none");
}

function renderViews() {
  const auth = getValidAuth();
  els.authSection.classList.toggle("d-none", Boolean(auth));
  els.shopSection.classList.toggle("d-none", !auth);
}

function setActiveTab(tab) {
  state.activeTab = tab;
  const isLogin = tab === "login";
  els.loginForm.classList.toggle("d-none", !isLogin);
  els.registerForm.classList.toggle("d-none", isLogin);
  els.loginTabButton.classList.toggle("btn-primary", isLogin);
  els.loginTabButton.classList.toggle("btn-outline-primary", !isLogin);
  els.registerTabButton.classList.toggle("btn-primary", !isLogin);
  els.registerTabButton.classList.toggle("btn-outline-primary", isLogin);
}

function findProduct(productId) {
  return state.products.find((product) => product.id === productId);
}

function getCartItem(productId) {
  return state.cart.find((item) => item.productId === productId);
}

function normalizeQuantity(product, quantity) {
  const numeric = Number(quantity);
  if (!Number.isFinite(numeric) || numeric <= 0) {
    return 0;
  }

  const stock = Number(product?.stock ?? 0);
  if (stock <= 0) {
    return 0;
  }

  return Math.min(numeric, stock);
}

function addToCart(productId) {
  const product = findProduct(productId);
  if (!product) {
    return;
  }

  const existing = getCartItem(productId);
  if (existing) {
    existing.quantity = normalizeQuantity(product, Number(existing.quantity ?? 0) + 1);
    if (existing.quantity <= 0) {
      state.cart = state.cart.filter((item) => item.productId !== productId);
    }
  } else {
    state.cart.push({
      productId,
      quantity: normalizeQuantity(product, 1),
      discount: 0
    });
  }

  saveCart();
  renderCart();
}

function updateCartItem(productId, quantity) {
  const product = findProduct(productId);
  const normalized = normalizeQuantity(product, quantity);

  if (normalized <= 0) {
    state.cart = state.cart.filter((item) => item.productId !== productId);
  } else {
    const item = getCartItem(productId);
    if (item) {
      item.quantity = normalized;
    }
  }

  saveCart();
  renderCart();
}

function removeCartItem(productId) {
  state.cart = state.cart.filter((item) => item.productId !== productId);
  saveCart();
  renderCart();
}

function clearCart() {
  state.cart = [];
  saveCart();
  renderCart();
  els.receiptArea.innerHTML = "";
}

function calculateTotals() {
  const lines = state.cart.map((item) => {
    const product = findProduct(item.productId);
    if (!product) {
      return null;
    }

    const unitPrice = Number(product.unitPrice ?? 0);
    const quantity = Number(item.quantity ?? 0);
    const discount = Number(item.discount ?? 0);
    const lineSubtotal = unitPrice * quantity;
    const lineTotal = Math.max(0, lineSubtotal - discount);

    return {
      product,
      quantity,
      discount,
      lineTotal
    };
  }).filter(Boolean);

  const subtotal = lines.reduce((sum, line) => sum + line.lineTotal, 0);
  const tax = subtotal * TAX_RATE;
  const total = subtotal + tax;

  return { lines, subtotal, tax, total };
}

function renderCart() {
  const { lines, subtotal, tax, total } = calculateTotals();

  els.subtotalValue.textContent = formatMoney(subtotal);
  els.taxValue.textContent = formatMoney(tax);
  els.totalValue.textContent = formatMoney(total);

  if (lines.length === 0) {
    els.cartItems.innerHTML = `
      <tr>
        <td colspan="4">
          <div class="text-secondary py-4 text-center">Agrega productos al carrito para continuar.</div>
        </td>
      </tr>
    `;
    els.checkoutButton.disabled = true;
    return;
  }

  els.checkoutButton.disabled = false;
  els.cartItems.innerHTML = lines.map((line) => `
    <tr data-product-id="${line.product.id}">
      <td>
        <div class="cart-row-name">${escapeHtml(line.product.name)}</div>
        <div class="cart-row-sku">${escapeHtml(line.product.sku)}</div>
      </td>
      <td class="text-center">
        <input class="form-control form-control-sm qty-input" type="number" min="1" step="1" value="${line.quantity}">
      </td>
      <td class="text-end">${formatMoney(line.lineTotal)}</td>
      <td class="text-end">
        <button class="btn btn-sm btn-outline-danger remove-item" type="button">Quitar</button>
      </td>
    </tr>
  `).join("");

  els.cartItems.querySelectorAll("tr[data-product-id]").forEach((row) => {
    const productId = Number(row.dataset.productId);
    const qtyInput = row.querySelector(".qty-input");
    const removeButton = row.querySelector(".remove-item");

    qtyInput.addEventListener("change", () => updateCartItem(productId, qtyInput.value));
    removeButton.addEventListener("click", () => removeCartItem(productId));
  });
}

function renderProductsEmpty(text) {
  els.productsGrid.innerHTML = `
    <div class="text-secondary py-4">${escapeHtml(text)}</div>
  `;
}

function renderProducts() {
  if (!state.products.length) {
    renderProductsEmpty("No hay productos cargados.");
    return;
  }

  els.productsGrid.innerHTML = state.products.map((product) => {
    const stock = Number(product.stock ?? 0);
    const disabled = stock <= 0;
    return `
      <article class="product-card">
        <div class="product-meta">
          <div>
            <div class="product-name">${escapeHtml(product.name)}</div>
            <div class="product-sku">${escapeHtml(product.sku)}</div>
          </div>
          <span class="badge ${disabled ? "text-bg-secondary" : "text-bg-success"}">${disabled ? "Sin stock" : "Disponible"}</span>
        </div>
        <div class="product-description">${escapeHtml(product.description || "Sin descripción")}</div>
        <div class="d-flex justify-content-between align-items-center">
          <span class="fw-semibold">${formatMoney(product.unitPrice)}</span>
          <span class="product-stock">${stock.toFixed(0)} unidades</span>
        </div>
        <div class="product-actions">
          <button class="btn btn-primary add-product" type="button" data-product-id="${product.id}" ${disabled ? "disabled" : ""}>
            Agregar al carrito
          </button>
        </div>
      </article>
    `;
  }).join("");

  els.productsGrid.querySelectorAll(".add-product").forEach((button) => {
    button.addEventListener("click", () => addToCart(Number(button.dataset.productId)));
  });
}

async function loadProducts(search = "") {
  const auth = getValidAuth();
  if (!auth) {
    return;
  }

  els.productsGrid.innerHTML = `
    <div class="text-secondary py-4">Cargando productos...</div>
  `;

  const query = new URLSearchParams();
  query.set("active", "true");
  if (search.trim()) {
    query.set("search", search.trim());
  }

  try {
    state.products = await apiFetch(`/api/products?${query.toString()}`);
    syncCartWithProducts();
    renderProducts();
    renderCart();
  } catch (error) {
    renderProductsEmpty("No fue posible cargar el catálogo.");
    showMessage(error.message, "danger");
  }
}

function syncCartWithProducts() {
  state.cart = state.cart
    .map((item) => {
      const product = findProduct(item.productId);
      if (!product) {
        return null;
      }

      const quantity = normalizeQuantity(product, item.quantity);
      if (quantity <= 0) {
        return null;
      }

      return { ...item, quantity };
    })
    .filter(Boolean);
  saveCart();
}

async function login(event) {
  event.preventDefault();

  try {
    const response = await apiFetch("/api/auth/login", {
      method: "POST",
      body: JSON.stringify({
        email: els.loginEmail.value.trim(),
        password: els.loginPassword.value
      })
    });

    storeAuth(response);
    showMessage("Sesión iniciada correctamente.", "success");
    await loadProducts(els.searchInput.value);
  } catch (error) {
    showMessage(error.message, "danger");
  }
}

async function register(event) {
  event.preventDefault();

  try {
    const response = await apiFetch("/api/auth/register-client", {
      method: "POST",
      body: JSON.stringify({
        fullName: els.registerFullName.value.trim(),
        documentNumber: els.registerDocumentNumber.value.trim(),
        email: els.registerEmail.value.trim(),
        password: els.registerPassword.value,
        businessName: els.registerBusinessName.value.trim(),
        phone: els.registerPhone.value.trim()
      })
    });

    storeAuth(response);
    showMessage("Registro completado. Ya puedes comprar.", "success");
    await loadProducts(els.searchInput.value);
  } catch (error) {
    showMessage(error.message, "danger");
  }
}

async function checkout() {
  const auth = getValidAuth();
  if (!auth) {
    showMessage("Debes iniciar sesión para comprar.", "warning");
    return;
  }

  const { lines, total } = calculateTotals();
  if (lines.length === 0) {
    showMessage("Agrega productos al carrito antes de confirmar la compra.", "warning");
    return;
  }

  if (!auth.customerId) {
    showMessage("No se encontró el cliente asociado a la cuenta autenticada.", "danger");
    return;
  }

  els.checkoutButton.disabled = true;
  els.checkoutButton.textContent = "Procesando...";

  try {
    const payload = {
      customerId: auth.customerId,
      items: lines.map((line) => ({
        productId: line.product.id,
        quantity: line.quantity,
        discount: Number(line.discount ?? 0)
      }))
    };

    const sale = await apiFetch("/api/sales", {
      method: "POST",
      body: JSON.stringify(payload)
    });

    clearCart();
    const receiptUrl = sale.receiptFileName ? `${String(CONFIG.apiBaseUrl ?? "").replace(/\/$/, "")}/recibos/${encodeURIComponent(sale.receiptFileName)}` : null;
    els.receiptArea.innerHTML = receiptUrl
      ? `
        <div class="receipt-box">
          <div class="fw-semibold mb-1">Comprobante listo</div>
          <div class="mb-2">La compra fue registrada por ${formatMoney(total)} y el comprobante fue enviado al correo del cliente.</div>
          <a class="btn btn-sm btn-outline-primary" href="${receiptUrl}" target="_blank" rel="noopener">Descargar PDF</a>
        </div>
      `
      : `
        <div class="receipt-box">
          <div class="fw-semibold mb-1">Compra confirmada</div>
          <div>El comprobante fue enviado al correo del cliente.</div>
        </div>
      `;

    showMessage("Compra registrada correctamente.", "success");
    await loadProducts(els.searchInput.value);
  } catch (error) {
    showMessage(error.message, "danger");
  } finally {
    els.checkoutButton.disabled = false;
    els.checkoutButton.textContent = "Confirmar compra";
  }
}

function initEventHandlers() {
  els.loginTabButton.addEventListener("click", () => setActiveTab("login"));
  els.registerTabButton.addEventListener("click", () => setActiveTab("register"));
  els.loginForm.addEventListener("submit", login);
  els.registerForm.addEventListener("submit", register);
  els.logoutButton.addEventListener("click", () => clearAuth());
  els.checkoutButton.addEventListener("click", checkout);
  els.clearCartButton.addEventListener("click", clearCart);
  els.searchForm.addEventListener("submit", (event) => {
    event.preventDefault();
    loadProducts(els.searchInput.value);
  });
}

function restoreAuth() {
  if (!state.auth) {
    return;
  }

  if (isExpired(state.auth)) {
    clearAuth({ silent: true });
    return;
  }

  if (!isClientAuth(state.auth)) {
    clearAuth({ silent: true });
    return;
  }

  startAuthTimer(state.auth);
  renderSession();
  renderViews();
}

function bootstrap() {
  initEventHandlers();
  setActiveTab(state.activeTab);
  restoreAuth();
  renderSession();
  renderViews();
  renderCart();

  if (getValidAuth()) {
    loadProducts();
  } else {
    renderProductsEmpty("Inicia sesión para ver el catálogo.");
  }
}

bootstrap();
