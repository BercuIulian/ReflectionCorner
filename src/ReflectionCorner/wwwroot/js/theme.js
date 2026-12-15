// Persists the light/dark choice so _Host.cshtml can render the right theme on the next request.
window.rcTheme = {
    set: function (mode) {
        var value = mode === "dark" ? "dark" : "light";
        document.cookie = "rc-theme=" + value + "; path=/; max-age=31536000; samesite=lax";
    }
};
