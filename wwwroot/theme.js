
window.themeManager = {
    getTheme: function () {
        const theme = localStorage.getItem("app-theme") || "light";
        return ["light", "dark", "custom"].includes(theme) ? theme : "light";
    },

    setTheme: function (theme) {
        if (!["light", "dark", "custom"].includes(theme)) {
            theme = "light";
        }

        localStorage.setItem("app-theme", theme);
        this.applyTheme();
    },

    getAccent: function () {
        const accent = localStorage.getItem("app-accent") || "blue";
        return ["blue", "purple", "green", "orange"].includes(accent)
            ? accent : "blue";
    },

    setAccent: function (accent) {
        if (!["blue", "purple", "green", "orange"].includes(accent)) {
            accent = "blue";
        }

        localStorage.setItem("app-accent", accent);
        this.applyTheme();
    },

    getDensity: function () {
        const density = localStorage.getItem("app-density") || "comfortable";
        return ["comfortable", "compact"].includes(density)
            ? density : "comfortable";
    },

    setDensity: function (density) {
        if (!["comfortable", "compact"].includes(density)) {
            density = "comfortable";
        }

        localStorage.setItem("app-density", density);
        this.applyTheme();
    },

    applyTheme: function () {
        const theme = this.getTheme();
        const accent = this.getAccent();
        const density = this.getDensity();

        document.body.classList.remove(
            "light-theme",
            "dark-theme",
            "custom-theme",
            "compact-mode",
            "comfortable-mode"
        );

        document.body.classList.add(theme + "-theme");
        document.body.classList.add(density + "-mode");

        document.body.dataset.accent = accent;
    },

    loadTheme: function () {
        this.applyTheme();
    }
};

window.addEventListener("DOMContentLoaded", function () {
    window.themeManager.loadTheme();
});
