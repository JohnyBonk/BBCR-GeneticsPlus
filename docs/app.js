// ---------------------------------------------------------------------------
// GitHub repo URL used by the GitHub / "Download latest release" buttons.
// ---------------------------------------------------------------------------

// GitHub repo (no trailing slash)
const REPO_URL = "https://github.com/JohnyBonk/BBCR-GeneticsPlus";

// ---------------------------------------------------------------------------

(function () {
  document.querySelectorAll("[data-repo-link]").forEach(function (a) {
    a.href = REPO_URL;
  });
  document.querySelectorAll("[data-repo-releases]").forEach(function (a) {
    a.href = REPO_URL.replace(/\/+$/, "") + "/releases/latest";
  });
})();