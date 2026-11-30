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

// Prints the standalone A4 stationery sheet; surrounding Blazor navigation is hidden by print CSS.
window.laPrintBilling = function () { window.print(); };
