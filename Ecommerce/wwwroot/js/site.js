const authKey = "stylecart.auth";
const productsPerPage = 12;
let products = [];
let adminProducts = [];
let productPage = 1;

function auth() {
    const raw = localStorage.getItem(authKey);
    if (!raw) return null;

    try {
        return JSON.parse(raw);
    } catch {
        localStorage.removeItem(authKey);
        return null;
    }
}

function isAdmin() {
    return auth()?.user?.role === "Admin";
}

function authHeaders() {
    const session = auth();
    return session ? { Authorization: `Bearer ${session.token}` } : {};
}

function money(value) {
    return `Rs ${new Intl.NumberFormat("en-IN", { maximumFractionDigits: 0 }).format(value)}`;
}

function escapeHtml(value) {
    return $("<div>").text(value ?? "").html();
}

function formatDateTime(value) {
    return new Intl.DateTimeFormat("en-IN", {
        dateStyle: "medium",
        timeStyle: "short"
    }).format(new Date(value));
}

function orderTimeline(order) {
    const placedAt = new Date(order.orderDate);
    const normalizedStatus = (order.status || "Pending").toLowerCase();
    const statusStep = normalizedStatus.includes("deliver") && !normalizedStatus.includes("out")
        ? 3
        : normalizedStatus.includes("out")
            ? 2
            : normalizedStatus.includes("ship")
                ? 1
                : 0;
    const steps = [
        { label: "Order Placed", icon: "bi-bag-check", days: 0 },
        { label: "Shipping", icon: "bi-box-seam", days: 1 },
        { label: "Out for Delivery", icon: "bi-truck", days: 3 },
        { label: "Delivered", icon: "bi-house-check", days: 4 }
    ];

    return steps.map((step, index) => {
        const date = new Date(placedAt);
        date.setDate(date.getDate() + step.days);
        const state = index < statusStep ? "complete" : index === statusStep ? "current" : "upcoming";
        return `
            <div class="order-step ${state}">
                <span class="order-step-icon"><i class="bi ${step.icon}"></i></span>
                <div>
                    <strong>${step.label}</strong>
                    <span>${index === 0 || index <= statusStep ? "" : "Expected "}${formatDateTime(date)}</span>
                </div>
            </div>`;
    }).join("");
}

function displayOrderStatus(status) {
    return !status || status.toLowerCase() === "pending" ? "Order Placed" : status;
}

function renderOrders(orders) {
    if (!orders.length) {
        $("#ordersList").html(`
            <div class="orders-empty">
                <i class="bi bi-bag-x"></i>
                <h5>No orders yet</h5>
                <p class="text-muted mb-0">Items you place will appear here with delivery tracking.</p>
            </div>`);
        return;
    }

    $("#ordersList").html(orders.map(order => `
        <article class="order-card">
            <div class="order-card-heading">
                <div>
                    <span class="order-number">Order #${order.id}</span>
                    <span class="text-muted">${formatDateTime(order.orderDate)}</span>
                </div>
                <div class="order-heading-total">
                    <span class="order-status">${escapeHtml(displayOrderStatus(order.status))}</span>
                    <strong>${money(order.totalAmount)}</strong>
                </div>
            </div>
            <div class="order-timeline">${orderTimeline(order)}</div>
            <div class="order-items">
                ${order.items.map(item => `
                    <div class="order-item">
                        ${item.imageUrl
                            ? `<img src="${escapeHtml(item.imageUrl)}" alt="${escapeHtml(item.productName)}">`
                            : `<span class="order-item-placeholder"><i class="bi bi-bag"></i></span>`}
                        <div>
                            <strong>${escapeHtml(item.productName)}</strong>
                            <span>${item.quantity} x ${money(item.price)}</span>
                        </div>
                        <strong>${money(item.totalPrice)}</strong>
                    </div>`).join("")}
            </div>
            <details class="order-details">
                <summary>View order details</summary>
                <div class="order-details-grid">
                    <div>
                        <span>Delivery address</span>
                        <strong>${escapeHtml(order.fullName)}</strong>
                        <p>${escapeHtml(order.address)}, ${escapeHtml(order.city)}, ${escapeHtml(order.state)} - ${escapeHtml(order.pincode)}</p>
                    </div>
                    <div>
                        <span>Contact</span>
                        <strong>${escapeHtml(order.phoneNumber)}</strong>
                        <p>${escapeHtml(order.email)}</p>
                    </div>
                </div>
            </details>
        </article>`).join(""));
}

async function loadOrders() {
    if (!auth()) {
        $("#ordersList").html(`<div class="alert alert-light border mb-0">Login to view and track your orders.</div>`);
        return;
    }

    renderOrders(await api("/api/orders"));
}

function notify(message, type = "success") {
    $("#alertHost").html(`<div class="alert alert-${type} alert-dismissible fade show" role="alert">
        ${message}<button type="button" class="btn-close" data-bs-dismiss="alert"></button>
    </div>`);
}

function requireLogin() {
    if (auth()) return true;
    bootstrap.Modal.getOrCreateInstance("#authModal").show();
    notify("Please login to continue.", "warning");
    return false;
}

function renderUser() {
    const session = auth();
    if (!session) {
        $("#currentUser").text("Guest");
        $("#logoutBtn").addClass("d-none");
        $(".admin-only, #adminPanel").addClass("d-none");
        return;
    }

    $("#currentUser").text(session.user.fullName);
    $("#logoutBtn").removeClass("d-none");
    $(".admin-only, #adminPanel").toggleClass("d-none", !isAdmin());
}

async function api(url, options = {}) {
    const response = await fetch(url, {
        ...options,
        headers: {
            "Content-Type": "application/json",
            ...authHeaders(),
            ...(options.headers || {})
        }
    });

    if (!response.ok) {
        const error = await response.json().catch(() => ({ message: "Request failed." }));
        const message = error.message || "Request failed.";
        const apiError = new Error(message);
        apiError.status = response.status;
        throw apiError;
    }

    return response.status === 204 ? null : response.json();
}

/*async function loadProducts(resetPage = true) {
    const rawSearch = ($("#searchInput").val() || "").trim();
    const search = encodeURIComponent(rawSearch);
    const category = encodeURIComponent($("#categoryFilter").val() || "");
    products = await api(`/api/products?search=${search}&category=${category}`);
    if (resetPage) {
        productPage = 1;
    }
    renderProductPage();
    if (rawSearch) {
        notify(`Showing ${products.length} result${products.length === 1 ? "" : "s"} for "${rawSearch}".`, "light");
    }
}*/
async function loadProducts(resetPage = true) {

    const search = encodeURIComponent($("#searchInput").val() || "");
    const category = encodeURIComponent($("#categoryFilter").val() || "");
    const size = encodeURIComponent($("#sizeFilter").val() || "");
    const color = encodeURIComponent($("#colorFilter").val() || "");
    const minPrice = $("#minPrice").val() || "";
    const maxPrice = $("#maxPrice").val() || "";

    const params = new URLSearchParams({
        search: $("#searchInput").val() || "",
        category: $("#categoryFilter").val() || "",
        size: $("#sizeFilter").val() || "",
        color: $("#colorFilter").val() || "",
        minPrice: $("#minPrice").val() || "",
        maxPrice: $("#maxPrice").val() || ""
    });

    products = await api(`/api/products?${params}`);

    if (resetPage)
        productPage = 1;

    renderProductPage();
}

/*async function loadWishlist() {

    if (!auth()) {
        $("#wishlistGridModal").html(`<div class="alert alert-light"> Login to view wishlist.</div>`);
        return;
    }

    const wishlist = await api("/api/products/wishlist");

    console.log("Wishlist Data:", wishlist);

    renderProducts("#wishlistGridModal", wishlist, "Your wishlist is empty.");
}*/

async function loadWishlist() {

    if (!auth()) {
        $("#wishlistGridModal").html(
            `<div class="alert alert-light">Login to view wishlist.</div>`
        );
        return;
    }

    const wishlist = await api("/api/products/wishlist");

    console.log("Wishlist Data:", wishlist);

    renderProducts(
        "#wishlistGridModal",
        wishlist,
        "Your wishlist is empty."
    );

    console.log(
        "Rendered HTML:",
        $("#wishlistGridModal").html()
    );
}


function renderProducts(target, items, emptyMessage) {
    if (!items.length) {
        $(target).html(`<div class="alert alert-light border">${emptyMessage}</div>`);
        return;
    }

    $(target).html(items.map(item => productCard(item)).join(""));
}

function renderProductPage() {
    const totalPages = Math.max(1, Math.ceil(products.length / productsPerPage));
    productPage = Math.min(Math.max(productPage, 1), totalPages);

    const start = (productPage - 1) * productsPerPage;
    const pageItems = products.slice(start, start + productsPerPage);
    renderProducts("#productGrid", pageItems, "No products matched your search.");
    renderProductPagination(totalPages);
}

function renderProductPagination(totalPages) {
    if (!products.length || totalPages <= 1) {
        $("#productPagination").empty();
        return;
    }

    const pageButtons = Array.from({ length: totalPages }, (_, index) => {
        const page = index + 1;
        return `<button class="page-number ${page === productPage ? "active" : ""}" type="button" data-page="${page}" aria-label="Go to page ${page}" ${page === productPage ? 'aria-current="page"' : ""}>${page}</button>`;
    }).join("");

    $("#productPagination").html(`
        <button class="page-step" type="button" data-page="${productPage - 1}" ${productPage === 1 ? "disabled" : ""}>Previous</button>
        <div class="page-numbers">${pageButtons}</div>
        <button class="page-step" type="button" data-page="${productPage + 1}" ${productPage === totalPages ? "disabled" : ""}>Next</button>
    `);
}

function productCard(item) {
    return `
        <article class="product-card">
            <img src="${item.imageUrl}" alt="${item.name}">
            <button class="wishlist-btn" data-id="${item.id}" title="Wishlist"> <i class="bi ${item.isLiked ? "bi-heart-fill" : "bi-heart"}"></i>
            </button>
            <div class="product-body">
                <div class="meta-line">${item.category} - ${item.brand} - ${item.color}</div>
                <h3 class="product-title h5">${item.name}</h3>
                <div><span class="price">${money(item.price)}</span>${item.compareAtPrice ? `<span class="compare-price">${money(item.compareAtPrice)}</span>` : ""}</div>
                <div class="meta-line mt-1">Size: ${item.size} - Stock: ${item.stockQuantity} - Likes: ${item.likeCount}</div>
                <div class="card-actions">
                    
                    <button class="btn btn-dark add-btn" data-id="${item.id}">Add to cart</button>
                    <button class="btn btn-outline-dark details-btn" data-id="${item.id}" title="View details">Review</button>
                    <button class="btn btn-outline-dark details-btn" data-id="${item.id}" title="View details">Info</button>
                </div>
            </div>
        </article>`;
}

async function loadCart() {
    if (!auth()) {
        $("#cartItems").html(`<p class="text-muted mb-0">Login to view your cart.</p>`);
        $("#cartCount").text("0");
        $("#cartSubtotal").text(money(0));
        return;
    }

    const cart = await api("/api/cart");
    renderCart(cart);
}

function renderCart(cart) {
    $("#cartCount").text(cart.totalItems);
    $("#cartSubtotal").text(money(cart.subtotal));

    if (!cart.items.length) {
        $("#cartItems").html(`<p class="text-muted mb-0">Your cart is empty.</p>`);
        return;
    }

    $("#cartItems").html(cart.items.map(item => `
        <div class="cart-item">
            <img src="${item.imageUrl}" alt="${item.productName}">
            <div>
                <div class="fw-bold">${item.productName}</div>
                <div class="small text-muted">${item.quantity} x ${money(item.unitPrice)}</div>
            </div>
            <button class="btn btn-sm btn-outline-danger remove-cart-btn" data-id="${item.productId}">x</button>
        </div>
    `).join(""));
}

async function showDetails(productId) {
    const item = await api(`/api/products/${productId}`);
    $("#productDetails").html(`
        <div class="details-grid">
            <img src="${item.imageUrl}" alt="${item.name}">
            <div class="details-copy">
                <div class="d-flex justify-content-between align-items-start gap-3">
                    <div>
                        <p class="eyebrow mb-1">${item.category} - ${item.brand}</p>
                        <h2 class="fw-bold">${item.name}</h2>
                    </div>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
                </div>
                <p class="lead">${item.description}</p>
                <dl class="row">
                    <dt class="col-4">Color</dt><dd class="col-8">${item.color}</dd>
                    <dt class="col-4">Size</dt><dd class="col-8">${item.size}</dd>
                    <dt class="col-4">Stock</dt><dd class="col-8">${item.stockQuantity}</dd>
                    <dt class="col-4">Likes</dt><dd class="col-8">${item.likeCount}</dd>
                </dl>
                <div class="h3 fw-bold">${money(item.price)} ${item.compareAtPrice ? `<span class="compare-price h6">${money(item.compareAtPrice)}</span>` : ""}</div>
                <div class="d-grid gap-2 mt-4">
                    <button class="btn btn-dark btn-lg add-btn" data-id="${item.id}">Add to cart</button>
                    <button class="btn ${item.isLiked ? "btn-danger" : "btn-outline-danger"} like-btn" data-id="${item.id}">${item.isLiked ? "Remove from wishlist" : "Add to wishlist"}</button>
                </div>
            </div>
        </div>
    `);
    bootstrap.Modal.getOrCreateInstance("#productModal").show();
}

async function loadAdminProducts() {
    if (!isAdmin()) return;
    adminProducts = await api("/api/admin/products");
    $("#adminProductList").html(adminProducts.map(item => `
        <div class="admin-row">
            <img src="${item.imageUrl}" alt="${item.name}">
            <div>
                <div class="d-flex gap-2 flex-wrap align-items-center">
                    <strong>${item.name}</strong>
                    <span class="status-pill ${item.isActive ? "active" : "inactive"}">${item.isActive ? "Active" : "Inactive"}</span>
                </div>
                <div class="small text-muted">${item.category} - ${item.brand} - ${item.color} - ${item.size}</div>
                <div class="small">${money(item.price)} ${item.compareAtPrice ? `<span class="compare-price">${money(item.compareAtPrice)}</span>` : ""} - Stock ${item.stockQuantity} - Likes ${item.likeCount}</div>
            </div>
            <button class="btn btn-outline-dark edit-product-btn" data-id="${item.id}" type="button">Edit</button>
        </div>
    `).join(""));
}

function resetAdminForm() {
    const form = $("#adminProductForm")[0];
    form.reset();
    form.elements.id.value = "0";
    form.elements.isActive.checked = true;
}

function productRequestFromForm(form) {
    const data = Object.fromEntries(new FormData(form));
    return {
        name: data.name,
        category: data.category,
        brand: data.brand,
        size: data.size,
        color: data.color,
        description: data.description,
        imageUrl: data.imageUrl,
        price: Number(data.price),
        compareAtPrice: data.compareAtPrice ? Number(data.compareAtPrice) : null,
        stockQuantity: Number(data.stockQuantity),
        isActive: form.elements.isActive.checked
    };
}

function fillAdminForm(product) {
    const form = $("#adminProductForm")[0];
    form.elements.id.value = product.id;
    form.elements.name.value = product.name;
    form.elements.category.value = product.category;
    form.elements.brand.value = product.brand;
    form.elements.size.value = product.size;
    form.elements.color.value = product.color;
    form.elements.description.value = product.description;
    form.elements.imageUrl.value = product.imageUrl;
    form.elements.price.value = product.price;
    form.elements.compareAtPrice.value = product.compareAtPrice || "";
    form.elements.stockQuantity.value = product.stockQuantity;
    form.elements.isActive.checked = product.isActive;
    document.getElementById("adminPanel").scrollIntoView({ behavior: "smooth", block: "start" });
}

async function refreshSecureViews() {
    renderUser();
    await safeLoad(loadProducts);
    await safeLoad(loadCart);
    await safeLoad(loadWishlist);
    await safeLoad(loadAdminProducts);
}

async function safeLoad(loader) {
    try {
        await loader();
    } catch (error) {
        if (error.status === 401) {
            localStorage.removeItem(authKey);
            renderUser();
            await loadCart();
            await loadWishlist();
            notify("Your session expired. Please login again.", "warning");
            return;
        }

        notify(error.message, "danger");
    }
}

$(async function () {
    renderUser();

    function scheduleProductSearch() {
        window.clearTimeout(window.searchTimer);
        window.searchTimer = window.setTimeout(() => loadProducts().catch(error => notify(error.message, "danger")), 250);
    }

    $("#searchInput").on("input", scheduleProductSearch);
    $("#searchInput").on("keydown", function (event) {
        if (event.key === "Enter") {
            event.preventDefault();
            loadProducts().catch(error => notify(error.message, "danger"));
        }
    });
    $("#categoryFilter").on("change", scheduleProductSearch);
    $(".search-button").on("click", function () {
        loadProducts().catch(error => notify(error.message, "danger"));
    });

    $("#refreshWishlistBtn").on("click", function () {
        loadWishlist().catch(error => notify(error.message, "danger"));
    });

    $("#loginForm").on("submit", async function (event) {
        event.preventDefault();
        const body = Object.fromEntries(new FormData(this));
        try {
            const session = await api("/api/auth/login", { method: "POST", body: JSON.stringify(body) });
            localStorage.setItem(authKey, JSON.stringify(session));
            bootstrap.Modal.getOrCreateInstance("#authModal").hide();
            await refreshSecureViews();
            notify("Welcome back.");
        } catch (error) {
            notify(error.message, "danger");
        }
    });

    $("#registerForm").on("submit", async function (event) {
        event.preventDefault();
        const body = Object.fromEntries(new FormData(this));
        try {
            const session = await api("/api/auth/register", { method: "POST", body: JSON.stringify(body) });
            localStorage.setItem(authKey, JSON.stringify(session));
            bootstrap.Modal.getOrCreateInstance("#authModal").hide();
            await refreshSecureViews();
            notify("Your account is ready.");
        } catch (error) {
            notify(error.message, "danger");
        }
    });

    $("#logoutBtn").on("click", async function () {
        localStorage.removeItem(authKey);
        resetAdminForm();
        await refreshSecureViews();
    });

    $(document).on("click", ".details-btn", function () {
        showDetails($(this).data("id")).catch(error => notify(error.message, "danger"));
    });

    $(document).on("click", ".wishlist-btn, .like-btn", async function () {
        if (!requireLogin()) return;
        try {
            await api(`/api/products/${$(this).data("id")}/like`, { method: "POST" });
            await loadProducts(false);
            await loadWishlist();
            if ($(this).hasClass("like-btn")) {
                bootstrap.Modal.getOrCreateInstance("#productModal").hide();
            }
            notify("Wishlist updated.");
        } catch (error) {
            notify(error.message, "danger");
        }
    });

    $(document).on("click", "#productPagination button[data-page]", function () {
        const nextPage = Number($(this).data("page"));
        if (!nextPage || nextPage === productPage) return;

        productPage = nextPage;
        renderProductPage();
        document.getElementById("catalog").scrollIntoView({ behavior: "smooth", block: "start" });
    });

    $(document).on("click", ".add-btn", async function () {
        if (!requireLogin()) return;
        try {
            const productId = Number($(this).data("id"));
            const cart = await api("/api/cart/items", { method: "POST", body: JSON.stringify({ productId, quantity: 1 }) });
            renderCart(cart);
            notify("Added to cart.");
        } catch (error) {
            notify(error.message, "danger");
        }
    });

    $(document).on("click", ".remove-cart-btn", async function () {
        try {
            renderCart(await api(`/api/cart/items/${$(this).data("id")}`, { method: "DELETE" }));
        } catch (error) {
            notify(error.message, "danger");
        }
    });

    $("#clearCartBtn").on("click", async function () {
        if (!requireLogin()) return;
        try {
            renderCart(await api("/api/cart", { method: "DELETE" }));
        } catch (error) {
            notify(error.message, "danger");
        }
    });

    $("#newProductBtn, #cancelEditBtn").on("click", resetAdminForm);

    $(document).on("click", ".edit-product-btn", function () {
        const product = adminProducts.find(x => x.id === Number($(this).data("id")));
        if (product) fillAdminForm(product);
    });

    $("#adminProductForm").on("submit", async function (event) {
        event.preventDefault();
        if (!isAdmin()) return;

        const id = Number(this.elements.id.value);
        const request = productRequestFromForm(this);
        const method = id > 0 ? "PUT" : "POST";
        const url = id > 0 ? `/api/admin/products/${id}` : "/api/admin/products";

        try {
            await api(url, { method, body: JSON.stringify(request) });
            resetAdminForm();
            await loadAdminProducts();
            await loadProducts();
            notify("Product saved.");
        } catch (error) {
            notify(error.message, "danger");
        }
    });

/*    $("#wishlistModal").on("show.bs.modal", async function () {
        console.log("Wishlist modal opened");
        try {
            await loadWishlist();
        } catch (error) {
            notify(error.message, "danger");
        }
    });*/
    $("#wishlistModal").on("show.bs.modal", async function () {
        try {
            await loadWishlist();
        } catch (error) {
            notify(error.message, "danger");
        }
    });

    $("#ordersBtn").on("click", async function () {
        if (!requireLogin()) return;

        bootstrap.Modal.getOrCreateInstance("#ordersModal").show();
        $("#ordersList").html(`<div class="text-center py-5"><div class="spinner-border" role="status"></div></div>`);
        try {
            await loadOrders();
        } catch (error) {
            $("#ordersList").html(`<div class="alert alert-danger mb-0">${escapeHtml(error.message)}</div>`);
        }
    });

    $("#placeOrderBtn").on("click", async function () {

        if (!requireLogin())
            return;

        window.location.href = "/Home/Checkout";
    });

    $("#applyFilters").on("click", function () {
        loadProducts();
    });

    $("#sizeFilter").on("change", loadProducts);
    $("#colorFilter").on("change", loadProducts);
    $("#categoryFilter").on("change", loadProducts);

    $("#minPrice").on("input", scheduleProductSearch);
    $("#maxPrice").on("input", scheduleProductSearch);

    $("#sizeFilter").on("change", scheduleProductSearch);
    $("#colorFilter").on("change", scheduleProductSearch);

    await refreshSecureViews();
});

function renderAuthModal() {
    const session = auth();
    if (session) {
        // Logged in — show profile, hide guest tabs
        $("#guestView").addClass("d-none");
        $("#profileView").removeClass("d-none");
        $("#authModalTitle").text("My Profile");
        $("#profileName").val(session.user.fullName ?? "");
        $("#profileEmail").val(session.user.email ?? "");
        $("#profilePassword").val("");
    } else {
        // Guest — show login/register tabs, hide profile
        $("#guestView").removeClass("d-none");
        $("#profileView").addClass("d-none");
        $("#authModalTitle").text("Account");
    }
}

/*function renderUser() {
    const session = auth();
    if (!session) {
        $("#currentUser").text("Guest");
        $("#logoutBtn").addClass("d-none");
        $(".admin-only, #adminPanel").addClass("d-none");
        renderAuthModal();   // ? add this
        return;
    }

    $("#currentUser").text(session.user.fullName);
    $("#logoutBtn").removeClass("d-none");
    $(".admin-only, #adminPanel").toggleClass("d-none", !isAdmin());
    renderAuthModal();       // ? add this
}*/

$("#authModal").on("show.bs.modal", function () {
    renderAuthModal();
});

$("#profileForm").on("submit", async function (event) {
    event.preventDefault();
    const body = Object.fromEntries(new FormData(this));
    // Send empty string password as null so backend ignores it
    if (!body.password) body.password = "";
    try {
        const session = await api("/api/auth/profile", {
            method: "PUT",
            body: JSON.stringify(body)
        });
        localStorage.setItem(authKey, JSON.stringify(session));  // fresh token saved
        bootstrap.Modal.getOrCreateInstance("#authModal").hide();
        await refreshSecureViews();
        notify("Profile updated successfully.");
    } catch (error) {
        notify(error.message, "danger");
    }
});

$(async function () {
    const checkoutForm = $("#checkoutForm");
    if (!checkoutForm.length) return;

    if (!auth()) {
        window.location.href = "/";
        return;
    }

    try {
        const cart = await api("/api/cart");
        $("#checkoutItems").html(
            cart.items.map(item => `
            <div class="d-flex justify-content-between mb-2">
                <span>
                    ${item.productName}
                    (${item.quantity})
                </span>

                <span>
                    ${money(item.lineTotal)}
                </span>
            </div>
        `).join("")
        );
        $("#checkoutTotal").text(money(cart.subtotal));
    } catch (error) {
        notify(error.message, "danger");
    }

    checkoutForm.on("submit", async function (event) {
        event.preventDefault();
        const body = Object.fromEntries(new FormData(this));

        try {
            const response = await api("/api/orders/place", {
                method: "POST",
                body: JSON.stringify(body)
            });
            sessionStorage.setItem("stylecart.lastOrder", JSON.stringify(response));
            window.location.href = `/Home/OrderSuccess?id=${response.orderId}`;
        } catch (error) {
            notify(error.message, "danger");
        }
    });
});
