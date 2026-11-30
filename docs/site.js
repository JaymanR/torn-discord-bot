// Interactive demo of the /reminders form. It mirrors what the bot does when the form is submitted
// (ReminderFormBuilder.DescribeChanges and ReminderMessageBuilder.CreateConfirmation), so the
// replies shown here match the real ones. Nothing is sent anywhere.
(function () {
  "use strict";

  // In the order the form lists them. "subject" is the wording used in the confirmation message.
  var CHOICES = [
    { id: "DrugCooldown", label: "Drug cooldown", subject: "the drug cooldown" },
    { id: "BoosterCooldown", label: "Booster cooldown", subject: "the booster cooldown" },
    { id: "EnergyFull", label: "Energy full", subject: "a full energy bar" },
    { id: "NerveFull", label: "Nerve full", subject: "a full nerve bar" },
    { id: "CompanyAddiction", label: "Company addiction", subject: "company addiction" }
  ];

  function inOrder(ids) {
    return CHOICES.filter(function (c) { return ids.indexOf(c.id) !== -1; });
  }

  function labels(ids) {
    return inOrder(ids).map(function (c) { return c.label; }).join(", ");
  }

  function describeChanges(before, after) {
    if (before.length === 0 && after.length === 0) return "No changes. You have no reminders on.";

    var groups = [
      ["Turned on", after.filter(function (x) { return before.indexOf(x) === -1; })],
      ["Turned off", before.filter(function (x) { return after.indexOf(x) === -1; })],
      ["Still on", after.filter(function (x) { return before.indexOf(x) !== -1; })]
    ];

    var lines = groups
      .filter(function (g) { return g[1].length > 0; })
      .map(function (g) { return g[0] + ": " + labels(g[1]); });

    var unchanged = before.length === after.length &&
      after.every(function (x) { return before.indexOf(x) !== -1; });

    if (unchanged) lines.unshift("No changes.");
    return lines.join("\n");
  }

  function confirmation(turnedOn) {
    var subjects = inOrder(turnedOn).map(function (c) { return c.subject; });
    var named = subjects.length === 1
      ? subjects[0]
      : subjects.slice(0, -1).join(", ") + " and " + subjects[subjects.length - 1];
    return "Reminders for " + named + " are now on.";
  }

  function message(caption, time, text, ephemeral) {
    var wrap = document.createElement("div");
    wrap.style.display = "grid";
    wrap.style.gap = "0.5rem";

    var cap = document.createElement("div");
    cap.className = "dc-cap";
    cap.textContent = caption;
    wrap.appendChild(cap);

    var msg = document.createElement("div");
    msg.className = "dc-msg";

    var av = document.createElement("img");
    av.className = "av";
    av.src = "assets/bot.svg";
    av.alt = "";
    msg.appendChild(av);

    var col = document.createElement("div");
    var head = document.createElement("div");
    head.className = "head";
    head.innerHTML = '<span class="name">Torn Discord Bot</span><span class="app">APP</span>';
    var t = document.createElement("span");
    t.className = "time";
    t.textContent = time;
    head.appendChild(t);
    col.appendChild(head);

    var body = document.createElement("div");
    body.className = "text";
    body.textContent = text;
    col.appendChild(body);

    if (ephemeral) {
      var only = document.createElement("div");
      only.className = "only";
      only.textContent = "Only you can see this";
      col.appendChild(only);
    }

    msg.appendChild(col);
    wrap.appendChild(msg);
    return wrap;
  }

  function init(root) {
    var form = root.querySelector("form");
    var out = root.querySelector(".demo-out");
    var checks = Array.prototype.slice.call(form.querySelectorAll('input[type="checkbox"]'));
    var saved = (root.getAttribute("data-before") || "").split(",").filter(Boolean);

    checks.forEach(function (box) { box.checked = saved.indexOf(box.value) !== -1; });

    form.addEventListener("submit", function (event) {
      event.preventDefault();

      var after = checks.filter(function (b) { return b.checked; }).map(function (b) { return b.value; });
      var turnedOn = after.filter(function (x) { return saved.indexOf(x) === -1; });

      out.textContent = "";
      out.appendChild(message("Reply in the channel", "Today at 9:44 AM", describeChanges(saved, after), true));

      if (turnedOn.length > 0) {
        var hr = document.createElement("hr");
        hr.className = "dc-hr";
        out.appendChild(hr);
        out.appendChild(message("Direct message", "Today at 9:44 AM", confirmation(turnedOn), false));
      }

      out.hidden = false;
      saved = after; // the bot remembers your choices, so submitting again compares against these
    });
  }

  Array.prototype.forEach.call(document.querySelectorAll('[data-demo="reminders"]'), init);
})();
