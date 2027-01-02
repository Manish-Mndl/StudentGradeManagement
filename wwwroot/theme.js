
window.themeManager = {
    getTheme: function () {
        return localStorage.getItem("app-theme") || "light";
    },

    setTheme: function (theme) {
        if (theme !== "light" && theme !== "dark") {
            theme = "light";
        }

        localStorage.setItem("app-theme", theme);

        document.body.classList.remove("light-theme", "dark-theme");
        document.body.classList.add(theme + "-theme");
    },

    loadTheme: function () {
        const theme = this.getTheme();

        document.body.classList.remove("light-theme", "dark-theme");
        document.body.classList.add(theme + "-theme");
    }
};

// Load the saved theme when the page starts.
window.addEventListener("DOMContentLoaded", function () {
    window.themeManager.loadTheme();
});
