// Sets page direction and language (called from the Localizer service).
window.laSetDir = function (dir, lang) {
    document.documentElement.setAttribute('dir', dir);
    document.documentElement.setAttribute('lang', lang);
};

// Saves a file received from the API to the user's computer.
window.laDownload = async function (fileName, contentStreamReference) {
    const arrayBuffer = await contentStreamReference.arrayBuffer();
    const blob = new Blob([arrayBuffer]);
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = fileName ?? '';
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(url);
};

// CODE expects a POST to its editor action URL; never put the editing token in a query string.
window.laOpenOfficeEditor = function (frameId, editorUrl, accessToken, tokenExpiry) {
    const frame = document.getElementById(frameId);
    if (!frame || !editorUrl || !accessToken) return;
    const form = document.createElement('form');
    form.method = 'POST';
    form.action = editorUrl;
    form.target = frame.name;
    form.style.display = 'none';
    for (const [name, value] of Object.entries({ access_token: accessToken, access_token_ttl: tokenExpiry })) {
        const input = document.createElement('input');
        input.type = 'hidden';
        input.name = name;
        input.value = String(value);
        form.appendChild(input);
    }
    // The POST navigation to the Collabora iframe is asynchronous. Keep the
    // form attached until the frame has navigated: removing it immediately
    // can cancel the submission in Chromium-based browsers.
    document.body.appendChild(form);
    frame.addEventListener('load', () => form.remove(), { once: true });
    form.submit();
};

// Print the actual 210 x 297 mm stationery, without the old automatic zoom
// (which made shorter bills occupy only the top of a sheet). The page itself
// is full A4, with the footer and signature area at the bottom.
window.laPrintBilling = function () {
    const sheet = document.querySelector('.billing-sheet');
    if (!sheet) return;

    // Don't silently clip a long lease agreement or shrink legal text until
    // unreadable. Notify the lawyer if the contents exceed the A4 layout.
    const overflow = sheet.scrollHeight - sheet.clientHeight;
    if (overflow > 3) {
        const rtl = document.documentElement.getAttribute('dir') === 'rtl';
        const message = rtl
            ? 'نص هذا المستند أطول من صفحة A4 واحدة. قلّل النص أو اسمح بصفحات إضافية حتى يبقى مقروءاً. هل تريد متابعة الطباعة؟'
            : 'This document contains more text than one A4 page can hold. Shorten the text or allow additional pages to keep it readable. Continue printing?';
        if (!window.confirm(message)) return;
    }
    window.print();
};
