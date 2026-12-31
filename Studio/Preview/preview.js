(function () {
    var SHOP = '/ExpansionStore.Server/shop/';
    var TAGS = { NEW: 1, SALE: 2, FREE: 3, HOT: 4, LIMITED: 5 };
    var MARKERS = { NEW: 1, FREE: 2, SALE: 3 };
    var ARROW = '<div class="category-tree__state-message-arrow"><span class="arrow"><span class="arrow-line"></span>'
        + '<svg xmlns="http://www.w3.org/2000/svg" width="9" height="11" viewBox="0 0 9 11" fill="none" class="arrow-head"><path fill-rule="evenodd" clip-rule="evenodd" d="M0.490005 10.99L0 10.106L6.987 5.995V4.995L0 0.884L0.490005 0L8.987 4.995V5.995L0.490005 10.99Z" fill="white"></path></svg></span></div>';

    var state = null;
    var drag = null;
    var linkedTab = false;
    var count = 1;
    var shownHtml = {};
    var scrolls = {};
    var tokenPacks = {};

    function send(message) {
        if (window.chrome && window.chrome.webview) {
            window.chrome.webview.postMessage(message);
        }
    }

    function esc(text) {
        return String(text == null ? '' : text).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
    }

    function blank(text) {
        return !text || !String(text).trim();
    }

    function price(amount) {
        return String(amount).replace(/\B(?=(\d{3})+(?!\d))/g, ' ');
    }

    function byId(id) {
        return document.getElementById(id);
    }

    function put(id, html) {
        if (shownHtml[id] !== html) {
            shownHtml[id] = html;
            byId(id).innerHTML = html;
            return true;
        }
        return false;
    }

    function markers(labels, glow) {
        var html = '';
        (labels || []).slice(0, 2).forEach(function (label, index) {
            var name = label.toLowerCase();
            var side = index === 0 ? 'top' : 'bottom';
            if (glow) {
                html += '<span class="category-state-markers__glow category-state-markers__glow--' + esc(name) + ' category-state-markers__glow--' + side + '"></span>';
            }
            if (MARKERS[label]) {
                html += '<img class="textures-icon category-state-markers__icon category-state-markers__icon--' + name + ' category-state-markers__icon--' + side + '" src="' + SHOP + 'ExpansionsHub_Navigation_States_Icon_' + MARKERS[label] + '.png" alt draggable="false">';
            }
        });
        return html ? '<span class="category-state-markers" aria-hidden="true"><span class="category-state-markers__grid">' + html + '</span></span>' : '';
    }

    function tabAttributes(tab) {
        return ' data-tab="' + esc(tab.id) + '" data-takes="' + (tab.takesCards ? 1 : 0) + '"';
    }

    function background() {
        var layer = document.querySelector('.parallax-background');
        if (!layer) {
            return;
        }
        if (state.background) {
            layer.style.backgroundImage = 'url("' + state.background + '")';
            layer.style.backgroundSize = 'cover';
        } else {
            layer.style.backgroundImage = 'url(/ExpansionStore.Server/shop/ExpansionsHub_Background_Paralax_Store.jpg)';
            layer.style.backgroundSize = 'contain';
        }
    }

    function sidebar() {
        background();
        byId('sidebar').className = 'catalog-shell__sidebar';
        var html = '<div class="catalog-shell__sidebar-header">Categories</div>' +
            '<div class="category-tree relative main-drop-shadow">' +
            '<div class="category-tree__roots">';
        state.roots.forEach(function (tab) {
            html += '<button type="button" class="category-tree__root-button btn-grid-overlay ' + (tab.active ? 'category-tree__root-button--active' : 'category-tree__root-button--default') + (tab.own ? ' esa-own-tab' : '') + '"' + tabAttributes(tab) + '>';
            if (tab.icon) {
                html += '<img class="category-tree__root-icon" src="' + esc(tab.icon) + '" alt draggable="false">';
            }
            html += '<span class="category-tree__root-footer z-10"><span class="category-tree__root-label">' + esc(tab.name) + '</span></span>' + markers(tab.labels, true) + '</button>';
        });
        html += '</div>';
        html += '<div class="panel-with-overlay flex-1">' +
            '<div class="panel-bg-with-grid">' +
            '</div>' +
            '<div class="panel-with-overlay__scroll">' +
            '<div class="category-tree__content">';
        if (state.children.length === 0) {
            html += ARROW;
        } else {
            html += '<ul class="category-tree__list">';
            state.children.forEach(function (tab) {
                html += '<li class="category-tree-node"><button type="button" class="category-tree-node__button btn-grid-overlay ' + (tab.active ? 'category-tree-node__button--active' : '') + (tab.own ? ' esa-own-tab' : '') + '" tabindex="-1"' + tabAttributes(tab) + '>';
                html += '<span class="category-tree__node-icon">' + (tab.icon ? '<img class="object-contain" src="' + esc(tab.icon) + '" alt draggable="false">' : '') + '</span>';
                html += '<span class="category-tree-node__label">' + esc(tab.name) + '</span>' + markers(tab.labels, false) + '</button></li>';
            });
            html += '</ul>';
        }
        html += '</div></div></div>';
        html += '</div>';

        var roots = byId('sidebar').querySelector('.category-tree__roots');
        var place = roots ? roots.scrollTop : 0;
        if (put('sidebar', html)) {
            byId('sidebar').querySelector('.category-tree__roots').scrollTop = place;
        }
    }

    function nav() {
        var parent = state.product ? state.title : state.parent;
        var title = state.product ? state.product.name : state.title;
        var html = '<div class="main-layout__item-nav__block main-layout__item-nav__block-1">' +
            '<div class="s-category-header">' +
            '<span class="s-category-header__secondary">';
        html += blank(parent) ? '<span class="invisible">' + esc(title) + '</span>' : esc(parent);
        html += '</span><span class="s-category-header__primary">' + esc(title) + '</span></div></div>';
        html += '<div class="main-layout__item-nav__block main-layout__item-nav__block-2">' +
            '</div>' +
            '<div class="main-layout__item-nav__block main-layout__item-nav__block-3">' +
            '<div class="mr-3">' +
            '</div>';
        if (state.product) {
            html += '<a class="btn btn--secondary btn--size--med catalog-item-nav__back-btn" data-back="1" href="#">' +
                '<span class="btn-text">Back</span>' +
                '<div class="texture btn-texture" style="background-image: url(' + SHOP + 'ExpansionsHub_MainButton_172_Background_1.png);"></div></a>';
        }
        put('nav', html + '</div>');
    }

    function tags(list) {
        var html = '';
        (list || []).forEach(function (tag) {
            if (TAGS[tag]) {
                html += '<img class="product-tags__item" src="' + SHOP + 'ExpansionsHub_Tag_Full_' + TAGS[tag] + '.png" alt="' + tag + '" draggable="false">';
            }
        });
        return html;
    }

    function isFree(card) {
        return (card.tags || []).indexOf('FREE') >= 0;
    }

    function moving(card) {
        if (blank(card.moving)) {
            return '';
        }
        return ' data-moving="' + esc(card.moving) + '" data-still="' + esc(card.image) + '" data-moving-mode="' + (card.movingMode === 'loop' ? 'loop' : 'hover') + '"';
    }

    function arrangeInventory(cells, columns, shape) {
        var rows = Math.max(1, Math.floor(columns * shape));
        var used = new Array(columns * rows).fill(false);
        var placed = [];
        cells.forEach(function (cell) {
            for (var y = 0; y + cell.h <= rows; y++) {
                for (var x = 0; x + cell.w <= columns; x++) {
                    var indices = [];
                    for (var dy = 0; dy < cell.h; dy++) {
                        for (var dx = 0; dx < cell.w; dx++) {
                            indices.push((y + dy) * columns + x + dx);
                        }
                    }
                    if (indices.some(function (i) { return used[i]; })) {
                        continue;
                    }
                    indices.forEach(function (i) { used[i] = true; });
                    placed.push({ x: x, y: y, cell: cell });
                    return;
                }
            }
        });
        return { columns: columns, rows: rows, placed: placed, hidden: cells.length - placed.length };
    }

    function inventoryColor(value) {
        return /^#[0-9a-f]{3,8}$/i.test(value || '') ? value : '';
    }

    function inventoryGrid(cells, page) {
        if (!Array.isArray(cells)) {
            return '';
        }
        cells = cells.filter(function (cell) {
            return cell && /^[a-z0-9_-]+$/i.test(cell.image || '') &&
                Number.isInteger(cell.w) && cell.w > 0 && Number.isInteger(cell.h) && cell.h > 0;
        });
        if (!cells.length) {
            return '';
        }

        var min = page ? 6 : 3;
        var max = page ? 16 : 10;
        var shape = page ? 0.8 : 0.72;
        var largest = cells.slice().sort(function (a, b) { return b.w * b.h - a.w * a.h; });
        var layout = arrangeInventory(cells, min, shape);
        for (var c = min; c <= max && layout.hidden; c++) {
            var byValue = arrangeInventory(cells, c, shape);
            var bySize = arrangeInventory(largest, c, shape);
            var best = bySize.hidden < byValue.hidden ? bySize : byValue;
            if (best.hidden <= layout.hidden) {
                layout = best;
            }
        }

        function percent(part, whole) {
            return (part * 100 / whole).toFixed(4) + '%';
        }
        var html = '<div class="xs-grid xs-grid--' + (page ? 'page' : 'card') + '"><div class="xs-grid__area" style="padding-bottom:' +
            percent(layout.rows, layout.columns) + ';background-size:' + percent(1, layout.columns) + ' ' + percent(1, layout.rows) + '">';
        layout.placed.forEach(function (entry) {
            var cell = entry.cell;
            html += '<div class="xs-grid__cell" style="left:' + percent(entry.x, layout.columns) + ';top:' + percent(entry.y, layout.rows) +
                ';width:' + percent(cell.w, layout.columns) + ';height:' + percent(cell.h, layout.rows) + '">';
            html += '<div class="xs-grid__tint" style="background-color:' + inventoryColor(cell.color) + '"></div>';
            html += '<img class="xs-grid__icon" src="/files/shop/' + esc(cell.image) + '.webp" alt="" draggable="false">';
            if (cell.value) {
                html += '<span class="xs-grid__value" style="color:' + inventoryColor(cell.valueColor) + '">' + esc(cell.value) + '</span>';
            }
            html += '</div>';
        });
        html += '</div>';
        if (layout.hidden) {
            html += '<div class="xs-grid__more">+' + layout.hidden + ' more</div>';
        }
        return html + '</div>';
    }

    function cardArt(card) {
        var grid = inventoryGrid(card.inventory, false);
        if (grid) {
            return '<div class="product-card-carousel xs-grid-back">' + grid + '</div>';
        }
        if (!card.image) {
            return '<div class="esa-empty-picture"></div>';
        }
        return '<div class="product-card-carousel">' +
            '<div class="product-card-carousel__track product-card-carousel__track--vertical">' +
            '<img class="product-card-carousel__slide" src="' + esc(card.image) + '"' +
            moving(card) + ' alt draggable="false"></div></div>';
    }

    function cardInner(card) {
        var html = '<div class="grid-stack-item-content ' + (isFree(card) ? 'grid-stack-item-content--free' : 'grid-stack-item-content--default') + '"><div class="grid-stack-item-content__inner"><article class="product-card"><a class="cursor-pointer" href="#">';
        html += cardArt(card);
        html += '</a>' +
            '<div class="product-card__overlay">' +
            '</div>' +
            '<div class="product-card__vignette">' +
            '</div>' +
            '<header class="product-card__top">' +
            '<div class="product-tags product-card__tags">' + tags(card.tags) + '</div></header>';
        html += cardFooter(card);
        html += '</footer>' +
            '<div class="product-card__actions">' +
            '<div class="purchase-single-button purchase-showcase-button !w-[120px]">' +
            '<button class="button btn-grid-overlay button--gold button--md !w-full !h-full" tabindex="-1">' +
            '<span class="button__content">' +
            '<span class="button__label">' +
            '<img class="textures-icon purchase-showcase-button__icon" src="' + SHOP + 'ExpansionsHub_MainButtons_Icon_1.png" alt></span></span></button></div></div></article></div></div>';
        if (card.key) {
            html += '<div class="esa-flag">Yours</div><div class="esa-handle"><span></span></div>';
        }
        return html;
    }

    function cardFooter(card) {
        var html = '<footer class="product-card__bottom">' +
            '<div class="product-card__info product-card__info-hover">' +
            '<h3 class="product-card__title">' + esc(card.name) + '</h3><div class="product-card__subtitle-row"><h3 class="product-card__subtitle">' + esc(card.subtitle) + '</h3>';
        if (!blank(card.extra)) {
            html += '<span class="product-card__additional-subtitle product-card__additional-subtitle-desc">' + esc(card.extra) + '</span>';
        }
        html += '</div>';
        if (!blank(card.badge)) {
            html += '<div class="ticket-wrapper min-w-0 max-w-full tracking-[1px]">' +
                '<div class="ticket ticket-bonus">' +
                '<div class="ticket-body">' + esc(card.badge) + '</div></div></div>';
        }
        html += '<div class="product-card__price-row">';
        if (card.price == null) {
            html += '<span class="product-card__received">Unavailable</span>';
        } else {
            html += '<span class="product-card__currency"><img class="textures-icon" src="' + SHOP + 'ExpansionsHub_Currency_TC_Icon_1.png" alt></span><span class="product-card__price-current">' + price(card.price) + '</span>';
            if (card.percent != null && card.price > 0) {
                html += '<span class="product-card__price-old">' + price(card.oldPrice) + '</span><div class="ticket-wrapper tracking-[2px]"><div class="ticket ' + (isFree(card) ? 'ticket-free' : 'ticket-sale') + '"><div class="ticket-body">-' + card.percent + '%</div></div></div>';
            }
        }
        html += '</div></div>';
        if (card.count > 1) {
            html += '<div class="product-card__quantity"><span class="product-card__quantity-value">' + (card.count < 10 ? '0' : '') + card.count + '</span><span class="product-card__quantity-icon" aria-hidden="true"><img class="textures-icon" src="' + SHOP + 'ExpansionsHub_Box_Icon.png" alt></span></div>';
        }
        return html;
    }

    function box(x, y, w, h) {
        return 'top: calc(' + y + ' * var(--grid-cell-height)); left: calc(' + x + ' * var(--grid-column-width)); width: calc(' + w + ' * var(--grid-column-width)); height: calc(' + h + ' * var(--grid-cell-height));';
    }

    function firstGap() {
        for (var y = 0; ; y++) {
            for (var x = 0; x < 4; x++) {
                var taken = state.blocks.some(function (card) {
                    return x >= card.x && x < card.x + card.w && y >= card.y && y < card.y + card.h;
                });
                if (!taken) {
                    return { x: x, y: y };
                }
            }
        }
    }

    function note(text) {
        byId('scroll').innerHTML = '<div class="esa-note">' + esc(text) + '</div>';
        shownHtml.cards = null;
    }

    function renderTokens(scroll) {
        var groups = new Map();
        state.blocks.forEach(function (card) {
            var builtIn = !card.key && card.tokenPack;
            var kind = builtIn ? builtIn.kind : card.offer;
            if (!groups.has(kind)) {
                groups.set(kind, []);
            }
            groups.get(kind).push(card);
        });
        var html = '<div class="xs-tokens">';
        groups.forEach(function (packs, kind) {
            var picked = packs.find(function (card) { return tokenPacks[kind] === card.offer; }) || packs[0];
            var pack = picked.tokenPack;
            html += '<div class="xs-token esa-token-preview' + (picked.key && picked.key === state.selected ? ' esa-selected' : '') +
                '" data-key="' + esc(picked.key || '') + '">';
            if (picked.tokenIcon || picked.image) {
                html += '<img class="xs-token__icon" draggable="false" alt="" src="' + esc(picked.tokenIcon || picked.image) + '">';
            }
            html += '<div class="xs-token__name">' + esc(pack ? (pack.name || pack.kind) : picked.name) + '</div>' +
                '<div class="xs-token__text">' + esc(picked.subtitle || '') + '</div>' +
                '<div class="xs-token__owned">You have 0</div><div class="xs-token__more">' + esc(picked.description) + '</div>';
            html += packOptions(packs, picked, kind);
            html += '</div><div class="xs-token__price">' + (picked.price == null
                ? '<span class="xs-token__locked">' + esc(picked.extra || 'Unavailable') + '</span>'
                : '<img class="xs-token__coin" alt="TC" src="' + SHOP + 'ExpansionsHub_Currency_TC_Icon_1.png"><span>' + price(picked.price) + '</span>') +
                '</div>' +
                    '<button type="button" class="button btn-grid-overlay button--gold button--md xs-token__buy" data-token-buy="' + esc(picked.offer) + '"' + (picked.price == null ? ' disabled' : '') + '>' +
                '<span class="button__content"><span class="button__label"><span class="flex gap-1 items-center">' +
                '<img class="textures-icon mb-[7px]" src="' + SHOP + 'ExpansionsHub_MainButtons_Icon_1.png" alt="">' +
                '<span class="catalog-item-purchase__button-label">Buy</span></span></span></span></button></div>';
        });
        scroll.innerHTML = html + '</div>';
        shownHtml.cards = null;
    }

    function packOptions(packs, picked, kind) {
        var html = '<div class="s-tab-view xs-token__packs" style="--tab-columns:' + packs.length + '">';
        if (packs.length > 1) {
            html += '<div class="s-tab-view__nav">';
            packs.forEach(function (card) {
                html += '<button type="button" class="s-tab-view__tab' + (card === picked ? ' s-tab-view__tab--active' : '') +
                    '" data-token-kind="' + esc(kind) + '" data-token-pack="' + esc(card.offer) + '" aria-label="' + card.tokenPack.count + ' tokens" aria-pressed="' + (card === picked) + '"><span class="s-tab-view__tab-content"><span class="s-tab-view__tab-header">x' +
                    card.tokenPack.count + '</span></span></button>';
            });
            html += '</div>';
        }
        return html;
    }

    function closeTokenConfirmation() {
        var dialog = byId('esa-token-confirm');
        if (dialog) {
            var trigger = dialog.dataset.offer;
            dialog.remove();
            var button = Array.from(document.querySelectorAll('[data-token-buy]')).find(function (node) {
                return node.dataset.tokenBuy === trigger;
            });
            if (button) button.focus();
        }
    }

    function showTokenConfirmation(card) {
        closeTokenConfirmation();
        var dialog = document.createElement('div');
        dialog.id = 'esa-token-confirm';
        dialog.className = 's-dialog';
        dialog.dataset.offer = card.offer;
        dialog.setAttribute('role', 'dialog');
        dialog.setAttribute('aria-modal', 'true');
        dialog.setAttribute('aria-label', 'Purchase confirmation');
        var picture = card.purchaseImage || card.tokenIcon || card.image;
        dialog.innerHTML = '<div class="s-dialog__mask" data-token-close></div>' +
            '<div class="s-dialog__panel purchase-single-button__dialog-panel">' +
            '<div class="s-dialog__header"><div class="text-2xl">Purchase confirmation</div></div>' +
            '<div class="s-dialog__content"><div class="purchase-confirm"><div class="purchase-banner">' +
            '<div class="purchase-banner__inner"><div class="purchase-banner__media">' +
            (picture ? '<img class="purchase-banner__img purchase-banner__img--mono" alt="" src="' + esc(picture) + '">' : '') +
            '<div class="purchase-banner__scanlines"></div></div><div class="purchase-banner__meta">' +
            '<div class="purchase-banner__title">&quot;' + esc(card.name) + '&quot; × 1</div>' +
            '<div class="purchase-banner__subtitle">' + esc(card.subtitle) + '</div></div></div></div></div></div>' +
            '<div class="s-dialog__footer"><div class="purchase-confirm__footer"><div class="purchase-confirm__price-box">' +
            '<div class="purchase-confirm__price-box-currency"><div class="purchase-confirm__currency-wrapper">' +
            '<img class="textures-icon purchase-confirm__currency" alt="TC" src="' + SHOP + 'ExpansionsHub_Currency_TC_Icon_1.png"></div>' +
            '<span class="purchase-confirm__price-value">' + price(card.price) + '</span></div></div>' +
            '<div class="purchase-confirm__actions">' +
                '<button type="button" disabled class="btn btn--primary btn--size--lg btn--disabled">' +
                '<span class="btn-text">Buy</span>' +
                '</button>' +
            '<button type="button" class="btn btn--secondary btn--size--lg" data-token-close>' +
                '<span class="btn-text">Back</span>' +
                '</button>' +
                '</div>' +
                '</div>' +
                '</div>' +
                '</div>';
        document.body.appendChild(dialog);
        dialog.querySelector('button[data-token-close]').focus();
    }

    function page() {
        var scroll = byId('scroll');
        if (state.ownPage) {
            note('This tab has its own page in the game.');
            return;
        }
        if (state.tokens) {
            renderTokens(scroll);
            return;
        }
        if (!state.hasPage) {
            note('This tab only holds sub-tabs. Opening it in the game shows its first sub-tab.');
            return;
        }

        var slot = state.ownTab && state.marks ? firstGap() : null;
        var rows = slot ? Math.max(state.rows, slot.y + 1) : state.rows;
        var items = state.blocks.map(function (card) {
            var selected = card.key && card.key === state.selected;
            return {
                cls: 'grid-stack-item' + (card.key ? ' esa-own' : '') + (selected ? ' esa-selected' : ''),
                style: box(card.x, card.y, card.w, card.h),
                key: card.key,
                offer: card.offer,
                html: cardInner(card)
            };
        });

        var grid = scroll.querySelector('.grid-stack');
        var old = shownHtml.cards;
        if (!grid || !old || old.tab !== state.tab || old.items.length !== items.length) {
            var html = '<section class="p-2 h-full"><div class="grid-stack grid-stack--pending" data-rows="' + rows + '" style="--grid-column-width: 25%; --grid-margin-top: 10px; --grid-margin-right: 10px; --grid-margin-bottom: 10px; --grid-margin-left: 10px;">';
            items.forEach(function (item) {
                html += '<div class="' + item.cls + '" style="' + item.style + '" data-key="' + item.key + '" data-offer="' + item.offer + '">' + item.html + '</div>';
            });
            html += '<div class="grid-stack-item esa-add">' +
                '<div class="esa-add__box">+ Add a card</div>' +
                '</div>' +
                '<div class="esa-place">' +
                '</div>' +
                '</div>' +
                '</section>';
            scroll.innerHTML = html;
            scroll.scrollTop = scrolls[state.tab] || 0;
            grid = scroll.querySelector('.grid-stack');
        } else {
            items.forEach(function (item, index) {
                var element = grid.children[index];
                element.className = item.cls;
                element.style.cssText = item.style;
                element.dataset.key = item.key;
                element.dataset.offer = item.offer;
                if (old.items[index].html !== item.html) {
                    element.innerHTML = item.html;
                }
            });
            grid.dataset.rows = rows;
        }
        shownHtml.cards = { tab: state.tab, items: items };

        var add = grid.querySelector('.esa-add');
        add.style.cssText = slot ? box(slot.x, slot.y, 1, 1) : 'display: none;';
        window.shopLayoutMosaic();
    }

    function tinted(file, colour) {
        var url = 'url(' + SHOP + file + ')';
        return '-webkit-mask-image: ' + url + '; mask-image: ' + url + '; background-color: ' + (colour || 'rgb(176, 186, 193)') + ';';
    }

    function tabState(list, active) {
        return list.length === 0 ? 's-tab-view__tab--hidden' : active ? 's-tab-view__tab--active' : '';
    }

    function tabButton(list, active, label, linked) {
        return '<button class="s-tab-view__tab ' + tabState(list, active) + '" data-linked="' + linked + '">' +
            '<span class="s-tab-view__tab-content">' +
            '<div class="textures-icon textures-icon--tinted s-tab-view__tab-icon" style="' + tinted('ExpansionsHub_Offers_Icon.png') + '"></div><span class="s-tab-view__tab-header">' + label + '</span><span class="s-tab-view__tab-badge">(' + list.length + ')</span></span></button>';
    }

    function composition(product) {
        var linked = product.related.length > 0 && (linkedTab || product.contents.length === 0);
        var list = linked ? product.related : product.contents;
        if (list.length === 0) {
            return '';
        }

        var arrow = 'ExpansionsHub_Arrow.png';
        var html = '<div class="catalog-item-composition">' +
            '<div class="s-tab-view" style="--tab-columns: 2;">' +
            '<div class="s-tab-view__nav">';
        html += tabButton(product.contents, !linked, 'Edition contents', 0) + tabButton(product.related, linked, 'Linked bundles', 1);
        html += '</div>' +
            '<div class="s-tab-view__panels">' +
            '<div class="s-tab-panel catalog-item-composition__bundle-carousel">' +
            '<div class="product-horizontal-carousel">' +
            '<button class="product-horizontal-carousel__arrow" disabled>' +
            '<div class="textures-icon textures-icon--tinted w-[16px] h-[28px] rotate-180" style="' + tinted(arrow, 'rgb(88, 93, 96)') + '"></div></button>';
        html += '<div class="product-horizontal-carousel__viewport">' +
            '<div class="product-horizontal-carousel__fade-left">' +
            '</div>' +
            '<div class="product-horizontal-carousel__fade-right">' +
            '</div>' +
            '<div class="product-horizontal-carousel__track">';
        list.forEach(function (part, index) {
            html += '<div class="product-horizontal-carousel__slide product-horizontal-carousel__slide--square">' +
                '<a class="product-horizontal-carousel__media" href="#" data-open="' + esc(part.id) + '"><div class="product-horizontal-carousel__counter">' + (index + 1) + '</div><img class="product-horizontal-carousel__image" src="' + esc(part.image) + '" alt draggable="false">' +
                '<div class="product-horizontal-carousel__meta">' +
                '<div class="product-horizontal-carousel__name">' + esc(part.name) + '</div><div class="product-horizontal-carousel__description">' + esc(part.description) + '</div>' +
                '</div>' +
                '<div class="product-horizontal-carousel__overlay">' +
                '<div class="product-horizontal-carousel__cta">' +
                '<div class="textures-icon textures-icon--tinted product-horizontal-carousel__cta-icon" style="' + tinted('ExpansionsHub_Links_MoveTo_Icon.png') + '"></div><span>Visit</span></div></div></a></div>';
        });
        html += '</div>' +
            '</div>' +
            '<button class="product-horizontal-carousel__arrow">' +
            '<div class="textures-icon textures-icon--tinted w-[16px] h-[28px]" style="' + tinted(arrow, 'rgb(88, 93, 96)') + '"></div></button></div></div></div></div></div>';
        return html;
    }

    var voiceAudio;

    function gallery(product) {
        var list = product.gallery;
        var html = '<div class="product-gallery">' +
            '<div class="product-gallery__viewer">' +
            '<img class="product-gallery__main-img product-gallery__main-img--visible" src="' + esc(list[0].url) + '" alt draggable="false">';
        if (list.length > 1) {
            html += '<div class="product-gallery__thumbs">';
            list.forEach(function (picture, index) {
                var clips = Array.isArray(picture.clips) ? picture.clips : [];
                var faction = picture.faction || '';
                var tag = clips.length ? 'button' : 'div';
                var classes = 'product-gallery__thumb ' + (index === 0 ? 'product-gallery__thumb--active' : '');
                var attributes = clips.length
                    ? ' type="button" aria-label="Preview ' + esc(faction) + ' voice" data-voice-clips="' + esc(JSON.stringify(clips)) + '"'
                    : ' data-picture="' + (picture.sound ? '' : esc(picture.url)) + '"';
                html += '<' + tag + ' class="' + classes + '"' + attributes + '>';
                if (picture.thumb) {
                    html += '<img src="' + esc(picture.thumb) + '" class="w-full h-full object-cover" alt draggable="false">';
                } else if (faction) {
                    html += '<span class="voice-preview-faction">' + esc(faction) + '</span>';
                }
                if (picture.sound) {
                    html += '<img class="textures-icon product-gallery__thumb__icon" src="' + SHOP + 'ExpansionsHub_Gallery_Icon_Sound.png" alt draggable="false">';
                }
                html += '<div class="product-gallery__thumb__vignette"></div></' + tag + '>';
            });
            html += '</div>';
        }
        return html + '</div></div>';
    }

    function counterButton(kind, icon, off) {
        return '<button class="button btn-grid-overlay button--dark button--sm button--square s-counter__button s-counter__button--' + kind + '" data-step="' + (kind === 'increase' ? 1 : -1) + '"' + (off ? ' disabled' : '') + '><span class="button__content"><span class="button__label"><img class="textures-icon" src="' + SHOP + 'ExpansionsHub_PaymentCounter_Icon_' + icon + '.png" alt></span></span></button>';
    }

    function unlocks(item) {
        var list = item.unlocks || [];
        if (!list.length) {
            return '';
        }
        var html = '<div class="xs-unlocks"><div class="xs-unlocks__title">Trader unlocks, sold for RUB</div>';
        list.forEach(function (line) {
            html += '<div class="xs-unlocks__line"><span class="xs-unlocks__trader">' + esc(line.trader) + '</span><span>' + esc(line.item) + '</span></div>';
        });
        return html + '</div>';
    }

    function product() {
        var item = state.product;
        var free = isFree(item);
        var sale = item.percent != null && item.price > 0;
        var html = '<div class="catalog-item-page">' +
            '<div class="catalog-item-page__body">' +
            '<div class="catalog-item-page__content">' +
            '<div class="product-tags catalog-item-page__tags pl-[13px]">' + tags(item.tags) + '</div>';
        var mask = item.tint === 'off' ? '' : '<div class="catalog-item-page__gallery__bg-mask' + (item.tint === 'light' ? ' catalog-item-page__gallery__bg-mask--light' : '') + '"></div>';
        var grid = inventoryGrid(item.inventory, true);
        var pictures = grid ? '<div class="xs-grid-page xs-grid-back">' + grid + '</div>' : gallery(item) + mask;
        html += '<div class="catalog-item-page__gallery">' + pictures + '</div><div class="common__vignette"></div>';
        html += '<div class="catalog-item-page__details">' +
            '<div class="catalog-item-summary">' +
            '<div class="catalog-item-summary__meta">' +
            '<span>Category: ' + esc(item.category) + '</span></div><h2 class="catalog-item-summary__title">' + esc(item.name) + '</h2></div>';
        html += '<div class="catalog-item-description"><p class="catalog-item-description__text">';
        String(item.description || '').split('\n').forEach(function (line) {
            html += esc(line.trim()) + '<br>';
        });
        html += '</p></div>' + unlocks(item) + composition(item) + productPurchase(item, free, sale);
        html += '</div></div></div></div>';

        var scroll = byId('scroll');
        if (scroll.dataset.product !== html) {
            scroll.innerHTML = html;
            scroll.dataset.product = html;
            shownHtml.cards = null;
        }
        window.shopLayoutCarousels();
    }

    function productPurchase(item, free, sale) {
        var html = '<div class="catalog-item-purchase">' +
            '<div class="catalog-item-purchase__content">' +
            '<div class="texture !absolute inset-0" style="background-image: url(' + SHOP + 'ExpansionsHub_PriceTag_Background_' + (free ? 'Free' : sale ? 'Sale' : 'Default') + '.png); background-size: cover; background-repeat: no-repeat;"></div>';
        html += '<div class="catalog-item-purchase__quantity-grid ' + (item.countable ? '' : 'invisible') + '"><span></span><span>' + esc(item.quantityLabel || 'Quantity') + ':</span><span class="font-bold">' + count + '</span></div><div class="catalog-item-purchase__price-row">';
        if (item.price != null) {
            html += '<div class="catalog-item-purchase__currency-block">' +
                '<span class="catalog-item-purchase__currency">' +
                '<img class="textures-icon h-full" src="' + SHOP + 'ExpansionsHub_Currency_TC_Icon_1.png" alt></span></div><span class="catalog-item-purchase__price">' + price(item.price * count) + '</span>';
            if (sale) {
                html += '<span class="catalog-item-purchase__old-price">' + price(item.oldPrice * count) + '</span>';
            }
        }
        html += '</div><div class="catalog-item-purchase__discount-row">';
        if ((free || sale) && item.percent != null) {
            html += '<div class="ticket-wrapper"><div class="ticket ' + (free ? 'ticket-free' : 'ticket-sale') + '"><div class="ticket-body">-' + item.percent + '%</div></div></div>';
        }
        html += '</div></div><div class="catalog-item-purchase__buy-row ' + (item.countable ? 'pr-[40px]' : 'px-[40px]') + '">';
        if (item.countable) {
            html += '<div class="s-counter"><div class="texture absolute inset-0" style="background-image: url(' + SHOP + 'ExpansionsHub_PaymentCounter_Background.png); background-size: cover; background-position: center center; background-repeat: no-repeat;">' +
                '</div>' + counterButton('increase', 1, count >= 999) + '<div class="s-counter__value">' + count + '</div>' + counterButton('decrease', 3, count <= 1) + '</div>';
        }
        html += '<div class="purchase-single-button catalog-item-purchase__button"><button class="button btn-grid-overlay ' + (free ? 'button--purple' : 'button--gold') + ' button--md !w-full !h-full"' + (item.price == null ? ' disabled' : '') + '>' +
            '<span class="button__content">' +
            '<span class="button__label">' +
            '<div class="flex gap-1 items-center">' +
            '<img class="textures-icon ' + (free ? '' : 'mb-[7px]') + '" src="' + SHOP + (free ? 'ExpansionsHub_MainButtons_Icon_Big_4.png' : 'ExpansionsHub_MainButtons_Icon_1.png') + '" alt><span class="catalog-item-purchase__button-label">' + esc(item.buyLabel || 'Buy') + '</span></div></span></span></button></div></div></div>';
        return html;
    }

    function render() {
        if (voiceAudio) {
            voiceAudio.pause();
            voiceAudio = null;
        }
        document.body.classList.toggle('esa-marks', state.marks);
        document.body.classList.toggle('esa-mixed', !state.ownTab && state.blocks.some(function (card) { return card.key; }));
        sidebar();
        nav();
        if (state.product) {
            product();
        } else {
            byId('scroll').dataset.product = '';
            page();
        }
    }

    window.showState = function (next) {
        var sameProduct = state && state.product && next.product && state.product.offer === next.product.offer;
        if (!sameProduct) {
            linkedTab = false;
            count = 1;
        }
        var selectionMoved = !state || state.selected !== next.selected;
        state = next;
        if (drag) {
            endDrag();
        }
        render();
        if (selectionMoved && state.selected && !state.product) {
            var element = document.querySelector('.grid-stack-item[data-key="' + state.selected + '"]');
            if (element) {
                element.scrollIntoView({ block: 'nearest' });
            }
        }
    };

    if (window.chrome && window.chrome.webview) {
        window.chrome.webview.addEventListener('message', function (event) {
            if (event.data.type === 'state') {
                window.showState(event.data);
            }
        });
    }

    byId('scroll').addEventListener('scroll', function () {
        if (state && !state.product) {
            scrolls[state.tab] = byId('scroll').scrollTop;
        }
    });

    document.addEventListener('click', function (event) {
        var target = event.target;
        if (!state || !target.closest) {
            return;
        }
        if (target.closest('a')) {
            event.preventDefault();
        }

        if (byId('esa-token-confirm')) {
            if (target.closest('[data-token-close]')) closeTokenConfirmation();
            return;
        }
        var buyToken = target.closest('[data-token-buy]');
        if (buyToken) {
            var offer = state.blocks.find(function (card) { return card.offer === buyToken.dataset.tokenBuy; });
            if (offer && offer.price != null) showTokenConfirmation(offer);
            return;
        }
        var pack = target.closest('[data-token-pack]');
        if (pack) {
            tokenPacks[pack.dataset.tokenKind] = pack.dataset.tokenPack;
            renderTokens(byId('scroll'));
            return;
        }
        var token = target.closest('.esa-token-preview[data-key]');
        if (token) {
            if (token.dataset.key && !state.fullscreen) {
                send({ type: 'card', key: token.dataset.key });
            }
            return;
        }
        var tab = target.closest('[data-tab]');
        if (tab) {
            send({ type: 'tab', tab: tab.dataset.tab });
            return;
        }
        if (target.closest('[data-back]')) {
            send({ type: 'back' });
            return;
        }
        if (target.closest('.esa-add__box')) {
            send({ type: 'add' });
            return;
        }
        if (state.fullscreen) {
            var card = target.closest('.grid-stack-item[data-offer]');
            if (card && card.dataset.offer) {
                send({ type: 'product', offer: card.dataset.offer });
                return;
            }
        }
        var open = target.closest('[data-open]');
        if (open) {
            send({ type: 'product', offer: open.dataset.open });
            return;
        }
        var linked = target.closest('[data-linked]');
        if (linked) {
            linkedTab = linked.dataset.linked === '1';
            product();
            return;
        }
        var step = target.closest('[data-step]');
        if (step) {
            count = Math.max(1, Math.min(999, count + parseInt(step.dataset.step, 10)));
            product();
            return;
        }
        var voice = target.closest('[data-voice-clips]');
        if (voice) {
            var clips = JSON.parse(voice.dataset.voiceClips);
            var next = Number(voice.dataset.nextClip || 0);
            var clip = clips[next];
            if (typeof clip === 'string' && /^\/files\/shop\/[a-f0-9]{24}\.wav$/i.test(clip)) {
                if (voiceAudio) {
                    voiceAudio.pause();
                }
                voiceAudio = new Audio(clip);
                voiceAudio.play().catch(function () {});
                voice.dataset.nextClip = (next + 1) % clips.length;
            }
            return;
        }

        var picture = target.closest('[data-picture]');
        if (picture && picture.dataset.picture) {
            document.querySelectorAll('.product-gallery__thumb').forEach(function (thumb) {
                thumb.classList.toggle('product-gallery__thumb--active', thumb === picture);
            });
            document.querySelector('.product-gallery__main-img').src = picture.dataset.picture;
        }
    });

    document.addEventListener('dblclick', function (event) {
        var item = event.target.closest && event.target.closest('.grid-stack-item[data-offer]');
        if (item) {
            send({ type: 'product', offer: item.dataset.offer });
        }
    });

    document.addEventListener('contextmenu', function (event) {
        event.preventDefault();
    });

    function hint(text) {
        var element = byId('esa-hint');
        element.style.display = text ? 'block' : 'none';
        element.textContent = text || '';
    }

    function cardOf(key) {
        return state.blocks.filter(function (card) { return card.key === key; })[0];
    }

    function groupOf(key) {
        var tab = parseInt(key.split(':')[0], 10);
        return state.groups.filter(function (group) { return group.tab === tab; })[0];
    }

    function fits(card, x, y) {
        if (x < 0 || y < 0 || x + card.w > 4) {
            return false;
        }
        return !state.blocks.some(function (other) {
            return other !== card && !(x + card.w <= other.x || other.x + other.w <= x || y + card.h <= other.y || other.y + other.h <= y);
        });
    }

    function showPlace(cls, left, top, width, height) {
        var place = document.querySelector('.esa-place');
        place.className = 'esa-place ' + cls;
        place.style.cssText = 'display: block; left: ' + left + 'px; top: ' + top + 'px; width: ' + width + 'px; height: ' + height + 'px;';
    }

    function hidePlace() {
        var place = document.querySelector('.esa-place');
        if (place) {
            place.style.display = 'none';
        }
        document.querySelectorAll('.esa-drop-tab').forEach(function (element) { element.classList.remove('esa-drop-tab'); });
    }

    function startDrag() {
        drag.moving = true;
        drag.element.classList.add('esa-dragging');
        drag.element.setPointerCapture(drag.pointer);
        document.body.classList.add('esa-dragging-now');
        var group = groupOf(drag.card.key);
        if (group.open) {
            drag.grid.dataset.rows = Math.max(state.rows, parseInt(drag.grid.dataset.rows, 10)) + drag.card.h;
            window.shopLayoutMosaic();
        }
    }

    function moveDrag(event) {
        var rect = drag.grid.getBoundingClientRect();
        var cell = rect.width / 4;
        drag.element.style.transform = 'translate(' + (event.clientX - drag.x) + 'px, ' + (event.clientY - drag.y + byId('scroll').scrollTop - drag.scroll) + 'px)';
        hidePlace();
        hint('');
        drag.drop = null;

        var under = document.elementFromPoint(event.clientX, event.clientY);
        var tab = under && under.closest('[data-tab]');
        if (tab) {
            if (tab.dataset.takes === '1' && tab.dataset.tab !== state.tab) {
                tab.classList.add('esa-drop-tab');
                drag.drop = { type: 'toTab', key: drag.card.key, tab: tab.dataset.tab };
                hint(tab.classList.contains('esa-own-tab') ? 'Move the card to this tab' : 'Also show the card in this store tab');
            } else if (tab.dataset.tab !== state.tab) {
                hint('This tab doesn\'t take cards');
            }
            return;
        }

        var other = under && under.closest('.grid-stack-item[data-key]');
        if (other && other !== drag.element && other.dataset.key) {
            var card = cardOf(other.dataset.key);
            var box = other.getBoundingClientRect();
            var wide = card.w >= 4;
            var after = wide ? event.clientY > box.top + box.height / 2 : event.clientX > box.left + box.width / 2;
            if (wide) {
                showPlace('esa-place--line', card.x * cell, (card.y + (after ? card.h : 0)) * cell - 4, card.w * cell, 8);
            } else {
                showPlace('esa-place--line', (card.x + (after ? card.w : 0)) * cell - 4, card.y * cell, 8, card.h * cell);
            }
            drag.drop = { type: 'next', key: drag.card.key, target: other.dataset.key, after: after };
            hint((after ? 'After ' : 'Before ') + card.name);
            return;
        }
        if (other && !other.dataset.key) {
            hint('The store\'s own cards stay where they are');
            return;
        }

        var x = Math.floor((event.clientX - rect.left) / cell) - drag.column;
        var y = Math.floor((event.clientY - rect.top) / cell) - drag.row;
        if (event.clientX < rect.left || event.clientX > rect.right || event.clientY < rect.top || event.clientY > rect.bottom) {
            return;
        }
        x = Math.max(0, Math.min(4 - drag.card.w, x));
        y = Math.max(0, y);
        var group = groupOf(drag.card.key);
        var inside = group.open || (y >= group.top && y + drag.card.h <= group.top + group.rows);
        var free = inside && fits(drag.card, x, y);
        showPlace(free ? 'esa-place--cell' : 'esa-place--no', x * cell + 10, y * cell + 10, drag.card.w * cell - 20, drag.card.h * cell - 20);
        if (free) {
            drag.drop = { type: 'cell', key: drag.card.key, x: x, y: y - group.top };
        } else {
            hint('No room for this card here');
        }
    }

    function endDrag() {
        clearInterval(drag.timer);
        drag.element.classList.remove('esa-dragging');
        drag.element.style.transform = '';
        document.body.classList.remove('esa-dragging-now');
        hidePlace();
        hint('');
        drag = null;
    }

    document.addEventListener('pointerdown', function (event) {
        var element = event.target.closest && event.target.closest('.grid-stack-item[data-key]');
        if (!state || state.fullscreen || !element || event.button !== 0) {
            return;
        }
        if (!element.dataset.key) {
            send({ type: 'storeCard', offer: element.dataset.offer });
            return;
        }

        var grid = element.parentElement;
        var cell = grid.getBoundingClientRect().width / 4;
        var box = element.getBoundingClientRect();
        drag = {
            element: element,
            grid: grid,
            card: cardOf(element.dataset.key),
            x: event.clientX,
            y: event.clientY,
            scroll: byId('scroll').scrollTop,
            column: Math.floor((event.clientX - box.left) / cell),
            row: Math.floor((event.clientY - box.top) / cell),
            moving: false,
            pointer: event.pointerId,
            last: event
        };
        drag.timer = setInterval(function () {
            if (!drag || !drag.moving) {
                return;
            }
            var area = byId('scroll').getBoundingClientRect();
            var edge = 70;
            var speed = drag.last.clientY < area.top + edge ? -14 : drag.last.clientY > area.bottom - edge ? 14 : 0;
            if (speed) {
                byId('scroll').scrollTop += speed;
                moveDrag(drag.last);
            }
        }, 16);
    });

    document.addEventListener('pointermove', function (event) {
        if (!drag) {
            return;
        }
        if (!drag.moving && Math.abs(event.clientX - drag.x) + Math.abs(event.clientY - drag.y) < 10) {
            return;
        }
        if (!drag.moving) {
            startDrag();
        }
        drag.last = event;
        moveDrag(event);
    });

    document.addEventListener('pointerup', function () {
        if (!drag) {
            return;
        }
        var drop = drag.drop;
        var moved = drag.moving;
        var key = drag.card.key;
        endDrag();
        if (moved) {
            send(drop || { type: 'refresh' });
        } else {
            send({ type: 'card', key: key });
        }
    });

    document.addEventListener('keydown', function (event) {
        if (byId('esa-token-confirm')) {
            if (event.key === 'Escape') {
                event.preventDefault();
                closeTokenConfirmation();
            } else if (event.key === 'Tab') {
                event.preventDefault();
            }
            return;
        }
        if (event.key === 'F11' || (state && state.fullscreen && event.key === 'Escape')) {
            event.preventDefault();
            if (!event.repeat) {
                send({ type: 'fullscreen' });
            }
            return;
        }
        if (state && state.fullscreen) {
            return;
        }
        if (event.key === 'Escape' && drag) {
            endDrag();
            send({ type: 'refresh' });
            return;
        }
        var modifiers = (event.altKey ? 1 : 0) | (event.ctrlKey ? 2 : 0) | (event.shiftKey ? 4 : 0) | (event.metaKey ? 8 : 0);
        var command = state && state.shortcuts && state.shortcuts[event.code + ':' + modifiers];
        if (command) {
            event.preventDefault();
            send({ type: 'key', key: command });
        } else if (event.key === 'Delete') {
            send({ type: 'key', key: 'delete' });
        }
    });

    send({ type: 'ready' });
})();
