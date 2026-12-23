(() => {
    'use strict';
    const persian = '۰۱۲۳۴۵۶۷۸۹';
    const excluded = 'script,style,textarea,input,option:not([value]),[contenteditable]:not([contenteditable="false"]),[data-keep-latin-digits]';
    const attributes = ['title', 'aria-label', 'placeholder', 'alt'];
    const format = value => value.replace(/[0-9\u0660-\u0669]/g, digit =>
        persian[digit.charCodeAt(0) - (digit <= '9' ? 48 : 0x660)]);

    function localize(node) {
        const element = node.nodeType === Node.ELEMENT_NODE ? node : node.parentElement;
        if (!element || element.closest(excluded)) return;
        if (node.nodeType === Node.TEXT_NODE) {
            const formatted = format(node.data);
            if (formatted !== node.data) node.data = formatted;
        } else if (node.nodeType === Node.ELEMENT_NODE) {
            for (const name of attributes) {
                const value = node.getAttribute(name);
                if (value === null) continue;
                const formatted = format(value);
                if (formatted !== value) node.setAttribute(name, formatted);
            }
        }
    }

    function localizeTree(root) {
        localize(root);
        if (root.nodeType !== Node.ELEMENT_NODE || root.closest(excluded)) return;
        const walker = document.createTreeWalker(root, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT, {
            acceptNode: node => node.nodeType === Node.ELEMENT_NODE && node.matches(excluded)
                ? NodeFilter.FILTER_REJECT : NodeFilter.FILTER_ACCEPT
        });
        while (walker.nextNode()) localize(walker.currentNode);
    }

    localizeTree(document.documentElement);
    new MutationObserver(records => {
        for (const record of records) {
            if (record.type === 'childList') {
                for (const node of record.addedNodes) localizeTree(node);
            } else {
                localize(record.target);
            }
        }
    }).observe(document.documentElement, {
        subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: attributes
    });
})();
