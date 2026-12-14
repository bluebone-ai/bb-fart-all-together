// Page state for the Wira web build. The page (wira-webapp-farttogether src/routes/index.tsx) sets
// window.__fartPage; when a phone is held upright the page rotates the canvas 90 degrees.
mergeInto(LibraryManager.library, {
  FartRotated: function () {
    var page = window.__fartPage;
    return page && page.rotated ? 1 : 0;
  },
  FartPlayerName: function () {
    var page = window.__fartPage;
    var name = (page && page.playerName) || "";
    var size = lengthBytesUTF8(name) + 1;
    var buffer = _malloc(size);
    stringToUTF8(name, buffer, size);
    return buffer;
  },
});
