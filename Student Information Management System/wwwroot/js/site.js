// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

document.addEventListener("click", (event) => {
  const link = event.target.closest("a[href]");
  if (!link || event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
  if (link.target || link.hasAttribute("download") || link.origin !== window.location.origin || link.hash && link.pathname === window.location.pathname) return;

  document.body.classList.add("is-navigating");
  const status = document.getElementById("navigationStatus");
  if (status) status.textContent = "Loading page";
});

window.addEventListener("pageshow", () => {
  document.body.classList.remove("is-navigating");
  const status = document.getElementById("navigationStatus");
  if (status) status.textContent = "";
});
