mergeInto(LibraryManager.library, {
  // the saves are written into the browser's storage for good (see WebStorage.cs); one write to storage at a
  // time - a save made while one is going comes after it
  BrindlemoorSyncFS: function () {
    if (typeof FS === 'undefined' || !FS.syncfs) return;
    var s = Module.__brSync || (Module.__brSync = { busy: false, again: false });
    if (s.busy) { s.again = true; return; }
    var go = function () {
      s.busy = true; s.again = false;
      FS.syncfs(false, function (err) {
        if (err) console.warn('[Save] syncfs: ' + err);
        s.busy = false;
        if (s.again) go();
      });
    };
    go();
  }
});
