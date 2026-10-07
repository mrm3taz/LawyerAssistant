// Sets page direction and language (called from the Localizer service).
window.laSetDir = function (dir, lang) {
    document.documentElement.setAttribute('dir', dir);
    document.documentElement.setAttribute('lang', lang);
};
