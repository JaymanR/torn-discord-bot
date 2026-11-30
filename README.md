# Torn Discord Bot

A Discord bot for [Torn](https://www.torn.com), a text-based online role-playing game. It sends players a direct
message when in-game cooldown timers end, when their energy or nerve is full, or when their company addiction
reaches a limit they set, and a daily report of what changed on their account. Link your Torn API key, pick what you
want, and the bot does the checking.

**[Website and step-by-step tutorials](https://jaymanr.github.io/torn-discord-bot/)**

## Getting started

1. [Create a key for this bot](https://www.torn.com/preferences.php#tab=api?step=addNewKey&user=bars,cooldowns,personalstats&title=Torn%20Discord%20Bot&company=employees&sensitiveData=1),
   which asks for your cooldowns, bars, personal stats and company employees, with sensitive data included. A
   Limited Access key works too.
2. Run `/register` and paste the key into the form that opens. The form has the same link.
3. Run `/reminders`, tick the reminders you want and submit the form.
4. For the [daily report](#daily-report), run `/settings` and press **Turn on** beside it.

The bot has to share a server with you, and that server's privacy settings must allow direct messages from server
members.

## Commands

| Command | What it does |
|---|---|
| `/register` | Links your Torn API key. Run it again to replace the key. |
| `/reminders` | Opens a form to turn reminders on or off. You need to register first. |
| `/verify-key` | Checks your saved key and, if it works, resumes your reminders. |
| `/settings` | Shows your settings, where you can change [snooze](#snooze), [quiet hours](#quiet-hours) and the [addiction threshold](#company-addiction), and turn the [daily report](#daily-report) on or off. You need to register first. |
| `/daily-report` | Shows your latest [daily report](#daily-report) again, for everyone in the channel to see. |
| `/stats` | Shows your [stats](#stats) as Torn reports them now, for everyone in the channel to see. You need to register first. |
| `/forget` | Deletes your stored API key, your settings and your saved stats. |

The bot's replies to these commands are visible only to you, apart from what `/daily-report` and `/stats` show.

## Reminders

| Reminder | When you get it | Buttons |
|---|---|---|
| Drug cooldown | When your drug cooldown ends | Items - Drugs |
| Booster cooldown | When your booster cooldown ends | Items |
| Energy full | When your energy bar is full | Gym |
| Nerve full | When your nerve bar is full | Crimes, Jail |
| Company addiction | When your company addiction reaches your threshold. Notifies daily while it stays above the threshold | Travel Agency |

You can turn on any combination. Each has its own messages and repeats, with buttons that open the matching
Torn page.

### How they work

- Reminders are off until you turn them on.
- When you turn a reminder on, the bot sends a direct message naming it, which also checks that it can reach you.
- A cooldown or bar reminder starts once the bot has seen something to wait for: a cooldown running, or a bar below
  full. Turning one on when there's nothing to wait for sends nothing until the next time.
- You get a message when the cooldown ends or the bar is full. If you don't start a new cooldown or spend from
  the bar, it's repeated: once, 15 minutes later, unless you change [snooze](#snooze).
- Starting a new cooldown of the same kind, or spending from the same bar, stops the repeats and begins the cycle
  again.
- Energy above 150 counts as stacking, so energy messages pause. Once your energy is 150 or less again, they start
  over from the first message as soon as your energy is full.

### Company addiction

The bot reads how much company effectiveness you lose to addiction, and messages you when that number reaches your
threshold. The threshold is 10 unless you press **Change threshold** in `/settings`, where you can pick any whole
number from 1 to 100.

- Torn records addiction once a day, between 18:00 and 18:15 TCT. The bot checks at 18:20 TCT, and messages you
  each day that you're at your threshold or above.
- Turning the alert on, or changing the threshold, also checks straight away, so you're told at once if you're
  already there. The 18:20 message still follows.
- Once your addiction drops below the threshold, the messages stop until a daily check finds it there again.
  [Snooze](#snooze) doesn't apply to this alert.
- Nothing is sent while you aren't in a company.
- The key needs your company's employee list with sensitive data, or Limited Access. Only your own entry is used.

### Snooze

Run `/settings` and press **Change snooze** to choose how reminders repeat. Your choice covers all your reminders
except [company addiction](#company-addiction).

| Setting | Choices | Default |
|---|---|---|
| Repeat a reminder | Never, once, 2, 3 or 5 times | Once |
| Time between repeats | 5, 15 or 30 minutes, 1 or 2 hours | 15 minutes |

A change also applies to reminders that are still repeating. One that has sent its last message doesn't start again
if you add repeats.

### Quiet hours

Quiet hours are times when the bot holds your reminders and daily report. They're off until you set them. Run
`/settings`:

- **Set hours** gives the days you tick the same start and end time, and sets your time zone. Each day can have
  different hours, so run it again for the other days.
- **Clear hours** removes the hours of the days you tick.

Each quiet period belongs to the day it starts. Friday 23:00 to 07:00 runs into Saturday morning, and Saturday 01:00
to 09:00 starts early on Saturday. An end time that isn't later than the start is on the next day, so the same two
times mean 24 hours.

Times are on the hour. You can pick Torn time, which is the default, or one of the listed time zones, which follow
daylight saving.

A reminder that falls due during quiet hours is sent when they end, if it still applies, and any snooze repeats
follow from then. The warning about a rejected key waits too. Replies to your commands, and the message confirming
new reminders, arrive as usual.

### Timing

The bot checks for due reminders once a minute. While there's time left on a cooldown or until a bar is full, that
reminder isn't due again until the time is expected to run out. If something refills your energy or nerve early,
the reminder still waits for the original time. Otherwise a reminder is checked every 5 minutes, so a new cooldown
or spent energy or nerve can take that long to be noticed. Company addiction is checked once a day, at 18:20 TCT.

If something goes wrong, the bot tries again later:

| Problem | Next try |
|---|---|
| Torn can't be reached or returns an error | 5 minutes |
| Torn rejects your key, or the key lacks access | 30 minutes |
| The bot can't send you a direct message | 1 hour |

If Torn says your key is invalid or paused, the bot sends you one direct message with buttons to check the key
again, create a new one or open your API key settings. It won't send another until your key has worked again or
you've registered a new one. The reply to `/reminders` also tells you, each time you submit the form with a reminder
ticked.

After unpausing a key, press **Check my key** or run `/verify-key` to resume your reminders straight away.

## Daily report

A direct message about what changed on your account since the day before. It's off until you turn it on in
`/settings`.

You get the summary first. Press **Show details** under a report for every stat that changed, and **Show summary**
to go back. The next report comes in the version you picked last.

The summary is one short table:

- Networth and how it changed
- Battle stats gained
- Crimes committed
- Attacks and defends
- Xanax and refills used
- Company addiction and overdoses

The detailed report has every stat that changed, under these headings:

| Section | What it shows |
|---|---|
| Money | Networth and its biggest changes, money mugged, bazaar and item market sales, stock profit |
| Training | Battle stat and work stat gains, with the Xanax, refills, drinks and boosters you used |
| Crimes | Crimes committed, by kind, and crime skill gains |
| Combat | Attacks and defends, Elo, faction respect and ranked war hits |
| Activity | Time played, busts, revives, bounties, missions, races and travel |
| Mishaps | Company addiction, overdoses, rehabs, and times hospitalized or jailed |

Anything that didn't change is left out, apart from networth and any company addiction.

- The bot reads your stats at 00:05 TCT and sends the report then, or when your quiet hours end. Each report says
  what period it covers.
- Turning it on saves your stats straight away, so the first report covers the time from then until the next 00:05.
- `/daily-report` shows the latest report again, in the version you picked last. The reply stays in the channel.
  Battle stats, work stats, stock profit, company addiction and the networth breakdown are only included when you
  use it in a direct message with the bot.
- To work out the changes, the bot saves your last two sets of these stats. Turning the report off deletes them.
- That means the button works only on your newest report, and only you can press it. Pressing it on an older one
  says that its stats are no longer saved.
- Company addiction is left out if you're not in a company and have none to show, or Torn doesn't send it.
- The key needs your personal stats with sensitive data, or Limited Access. A key made for the bot before the daily
  report existed doesn't have them, so create a new one and run `/register`.

## Stats

`/stats` shows your numbers as Torn reports them at that moment, with changes only when you ask to compare. It covers
the same things as the [daily report](#daily-report).

- You get the summary the first time. Press **Show details** under it for every stat, and **Show summary** to go
  back. The next `/stats` uses the one you chose last.
- Pick a time from the menu under the summary to compare with 1 day, 1 week, 1 month, 3 months or 1 year ago. The
  table then shows what each stat was, what it is now and the percentage it changed by, with shorter names and large
  amounts shortened. **Current** goes back to the plain summary.
- The earlier numbers come from Torn, which keeps them by day, so the reply says which date it compared with. A stat
  Torn has no earlier value for shows a dash instead, as company addiction always does.
- The detailed version has no comparison. Switching versions goes back to current numbers.
- Only the person who ran the command can use the button and menu, and each use reads the stats from Torn again.
- The reply stays in the channel. Battle stats, work stats, stock profit, company addiction and the networth
  breakdown are only included when you use it in a direct message with the bot.
- Your stats aren't saved, and it doesn't change what the next daily report counts from.
- It works with the daily report off. The view you pick here is separate from the daily report's.
- Your key needs the same access as for the daily report.

## Your API key

- The key is checked with Torn before it's saved.
- It's encrypted with AES-256-GCM before it's stored, and tied to your Discord account.
- It's sent to Torn in a request header and isn't written to the logs.
- `/forget` deletes it from the bot's database. You can also revoke it in your Torn API settings.

See the [Privacy Policy](https://jaymanr.github.io/torn-discord-bot/privacy.html) and
[Terms & Conditions](https://jaymanr.github.io/torn-discord-bot/terms.html).

## Running your own copy

The bot is written in C# on .NET 10, using [NetCord](https://netcord.dev) for Discord and SQLite for storage. It
needs two secrets:

| Secret | Configuration key | Secret file |
|---|---|---|
| Discord bot token | `Discord:Token` | `/run/secrets/discord_token` |
| 32-byte master key, base64 | `Security:MasterKey` | `/run/secrets/master_key` |

Generate a master key with `openssl rand -base64 32`, and keep it safe: saved API keys can't be read without it.

The database is `torndiscordbot.db` in the working directory unless `Database:Path` says otherwise. It's created
and updated when the bot starts.

### With the .NET SDK

Store the secrets with user secrets:

```bash
dotnet user-secrets set "Discord:Token" "<your bot token>" --project TornDiscordBot
```

```bash
dotnet user-secrets set "Security:MasterKey" "$(openssl rand -base64 32)" --project TornDiscordBot
```

User secrets are only loaded in the Development environment:

```bash
DOTNET_ENVIRONMENT=Development dotnet run --project TornDiscordBot
```

### With Docker

Put the secrets in `secrets/discord_token` and `secrets/master_key`, make sure UID 1654 can read them, then run:

```bash
docker compose up --build --detach
```

### Tests

```bash
dotnet test TornDiscordBot.slnx
```

### Deployment

Pushing to `main` runs the tests and publishes a container image. See the [deployment guide](deploy/README.md).

---

This is an independent project. It isn't affiliated with or endorsed by Torn or Discord.
