/* Shows the latest released version in the hero note, fetched live from the
 * GitHub API (CORS-enabled). Falls back to the build-time text on failure. */
(function () {
  "use strict";

  var el = document.getElementById("latest-version");
  if (!el) return;

  fetch("https://api.github.com/repos/gotoayman4/simple-salat-reminder/releases/latest")
    .then(function (res) {
      if (!res.ok) throw new Error("release lookup failed");
      return res.json();
    })
    .then(function (data) {
      var version = (data && data.tag_name || "").replace(/^v/, "");
      if (version) el.textContent = version;
    })
    .catch(function () {
      // Keep the static fallback text — never block the page on this.
    });
})();
