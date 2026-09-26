window.bbTheme = {
    set: function (mode) {
        var value = mode === "dark" ? "dark" : "light";
        var secure = location.protocol === "https:" ? "; Secure" : "";
        document.cookie = "bb-theme=" + value + "; Path=/; Max-Age=31536000; SameSite=Lax" + secure;
        document.body.dataset.theme = value;
    }
};
