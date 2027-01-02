# AppointMed Design Specification

Cool blue on near-white and navy, with Atkinson Hyperlegible Next throughout and a patient home organized around one upcoming-appointments panel. Applies to the Flutter app on mobile, tablet and desktop (in a web browser), and complements `frontend.md`.

## 1. Principles

1. **The next step is obvious.** Each screen has one primary button.
2. **Status is never a guess.** A request is not shown as a confirmed appointment.
3. **Calm and clear.** Cool blue and slate tones, flat surfaces with borders, no gradients, glows or resting shadows.
4. **Readable by everyone.** Large text, strong contrast, generous touch targets and a visible focus state.

## 2. Colour

| Token | Light | Dark | Use |
| --- | --- | --- | --- |
| primary | `#2347E8` | `#9DB0FF` | Buttons, links, focus, selected items |
| onPrimary | `#FFFFFF` | `#0B1648` | Text and icons on primary |
| primaryContainer | `#E8EDFF` | `#24326B` | Selected pills, quiet fills and active navigation |
| onPrimaryContainer | `#0D1F73` | `#DFE5FF` | Text and icons on primaryContainer |
| background | `#F5F7FB` | `#0B1020` | Screen background |
| surface | `#FFFFFF` | `#141B2E` | Top bars, cards, sheets, fields, bottom bars and rails |
| textPrimary | `#0D1526` | `#E8ECF6` | Headings and body |
| textSecondary | `#526078` | `#A9B4CA` | Supporting text |
| outline | `#7B879C` | `#7F8BA3` | Field and control borders |
| divider | `#E2E7F0` | `#29334A` | Card borders and separators |
| error | `#A5341F` | `#F2B4A4` | Errors and destructive actions |

Supporting ColorScheme roles stay in the same cool family:

| Role | Light | Dark |
| --- | --- | --- |
| secondary | `#3F5C99` | `#B4C3F0` |
| secondaryContainer | `#DDE5F7` | `#2B3B60` |
| tertiary | `#2F5D6B` | `#A8CDD9` |
| tertiaryContainer | `#D5E8EE` | `#1F3F4B` |
| surfaceContainerHighest | `#E5EAF3` | `#222C44` |
| inverseSurface | `#1B2540` | `#E8ECF6` |
| onInverseSurface | `#E8ECF6` | `#1B2438` |
| inversePrimary | `#9DB0FF` | `#2347E8` |

Primary carries actions, links, focus and selected states. primaryContainer carries selection pills and quiet highlights. Do not use gradients, glows or decorative colour washes. Never place body text directly on a decorative panel without checking contrast.

### Status badges

The status badge colours are unchanged. Every badge shows an icon and a word, so colour is never the only signal.

| Status | Label | Icon | Light text / fill | Dark text / fill |
| --- | --- | --- | --- | --- |
| Pending | Awaiting confirmation | hourglass | `#7A4F00` / `#FFF1CC` | `#FFD98A` / `#3D2E05` |
| Confirmed | Confirmed | check circle | `#0B5D3B` / `#DDF3E7` | `#9FE0BC` / `#0F3525` |
| Cancelled | Cancelled | cross circle | `#8C1D18` / `#FCE4E2` | `#FFB4AB` / `#46201D` |
| Completed | Completed | double check | `#1D4E89` / `#E1EDFB` | `#B5D3FF` / `#152C47` |
| NoShow | Missed | person off | `#5B3A78` / `#F0E6F7` | `#DCC2F0` / `#33223F` |

An expired request shows as Cancelled with the line "The request expired before it was confirmed."

## 3. Typography

Use **Atkinson Hyperlegible Next** everywhere: brand wordmark, headings, body, buttons, badges, times and numeric data. Bundle it in `assets/fonts/`, with the system sans-serif as fallback. There is no second display typeface.

| Style | Size / line height | Weight | Use |
| --- | --- | --- | --- |
| display | 40 / 44 | 600 | Auth panel statement, large figures |
| headline | 28 / 34 | 600 | Screen titles |
| title | 20 / 26 | 600 | Card and panel titles, appointment times |
| body | 16 / 25 | 400 | Main text |
| label | 14 / 20 | 700 | Buttons, badges, chips |
| caption | 13 / 18 | 400 | Hints and metadata |

Use sentence case. Respect the device text size up to at least 200%.

## 4. Spacing and shape

- **Spacing:** 4, 8, 12, 16, 24, 32, 48. Screen margin 16, card padding 16, section gap 24.
- **Radius:** cards and panels 14, buttons and fields 10, badges 10, bottom sheets 14 on top. Navigation pills are fully rounded.
- **Elevation:** no resting shadow. Cards and panels use a 1 px divider border; focus uses a 2 px primary border or an equally visible focus treatment. Dialogs, menus and bottom sheets use the same radius language.
- **Touch targets:** at least 48 × 48.
- **Width:** forms and single columns stop at 600. Page content stops at 1200.

### Responsive layouts

Layout follows the window width, not the device type, so resizing and rotation work.

| | Mobile (under 600) | Tablet (600 to 1023) | Desktop (1024 and up) |
| --- | --- | --- | --- |
| Navigation | Surface bottom bar with primaryContainer selection | Compact surface rail with primaryContainer selection | Surface top bar: brand left, page links with primaryContainer pills, theme and sign-out right |
| Margin / columns | 16 / 4 | 24 / 8 | 32 / 12 |
| Patient home | Greeting, full-width Book button below it, then the upcoming panel | Greeting and Book on the same row, then the upcoming panel | Greeting and Book on the same row, then the upcoming panel |
| Doctor list | One column | Two columns | Three columns with filters at the side |
| Date and time | Stacked | Calendar beside slots | Month calendar, slots and booking summary |
| Appointments | Month calendar, then day cards | Month calendar, then day cards | Month calendar beside day cards; past keeps table and details |
| Admin overview | Group panels stacked | Group panels in two columns | Group panels in three columns |
| Admin management | Cards | Compact table | Full table with filters |
| Dialogs and sheets | Bottom sheet | Centred dialog | Centred dialog or side panel |

Desktop also needs hover states, full keyboard navigation, a logical tab order, Esc to close dialogs and visible scrollbars. Touch targets stay at least 48 on touch screens.

```
Desktop patient home
┌──────────────────────────────────────────────────────────────────┐
│ AppointMed  [Home]  Appointments  Profile      theme   sign out  │
├──────────────────────────────────────────────────────────────────┤
│ Hello, Thandi                              [ Book appointment ]  │
│ ┌──────────────────────────────────────────────────────────────┐ │
│ │ Upcoming appointments                                        │ │
│ │ Saturday 2 January 2027                                      │ │
│ │ 09:00  Dr Naidoo                      [Confirmed]            │ │
│ │        Consultation                                          │ │
│ │ ──────────────────────────────────────────────────────────── │ │
│ │ Sunday 3 January 2027                                        │ │
│ │ 10:30  Dr Botha             [Awaiting confirmation]          │ │
│ │        Consultation                                          │ │
│ └──────────────────────────────────────────────────────────────┘ │
└──────────────────────────────────────────────────────────────────┘
```

## 5. Components

- **Primary button:** filled, 52 high, full width on phones. Shows a spinner and is disabled while sending.
- **Secondary button:** outlined. Destructive actions use error colour and a confirmation dialog.
- **Field:** label above, 10 radius, outline border, error message below with an icon.
- **Auth screens:** stacked wordmark and form on small screens; from 900 px wide, a primary panel sits beside the form reading "Book and manage your clinic appointments". No decorative rule or supporting line.
- **Appointment card:** date block on the left, then doctor, service, time and a rectangular status stamp. Cards inside a selected-day panel omit the date block because the panel heading already shows it.
- **Appointment calendar:** Monday-first month grid. Days with appointments carry a primary dot, the selected day fills with primary, and today has a primary outline. Prev/next arrows change the month. Selecting a day shows its cards below on small screens or beside it on wide screens; a day with no bookings shows a short empty card. Screen readers announce the full date, appointment count and selected state.
- **Tabs:** compact and left-aligned, with a label-width primary underline. Do not stretch tab indicators across the page.
- **Doctor card:** initials or photo, name, specialty and short bio. Do not show phone or practice numbers. The doctor step does not show a next-available time because that data is not fetched until a doctor and service are chosen.
- **Date selector:** horizontal week strip. Unavailable days are greyed, struck through and announced as unavailable.
- **Time slot chip:** grid grouped into Morning, Afternoon and Evening. Selected slots are filled and show a check.

## 6. Patient home

The sketch below shows desktop. Section 4 gives the tablet and mobile layouts.

- The header reads "Hello, {name}" with **Book appointment** on the right. On phones the button moves below the greeting and spans the full content width.
- One **Upcoming appointments** panel is the primary content.
- The panel lists at most four bookings, grouped under date headings.
- Each row shows the time, doctor, service and the true status badge. The whole row opens the appointment details.
- An expired request also shows "The request expired before it was confirmed."
- With no booking, the panel shows "You have no upcoming appointments" and a short explanation. Loading and error states stay in place.
- Let headings and spacing carry the hierarchy. Avoid uppercase kicker labels, index numbers, decorative arrows and rule-plus-caption decoration.

```
┌──────────────────────────────┐
│ Hello, Thandi                │
│ [     Book appointment     ] │
│                              │
│ ┌──────────────────────────┐ │
│ │ Upcoming appointments    │ │
│ │ Sat 2 January 2027       │ │
│ │ 09:00 Dr Naidoo          │ │
│ │       Consultation       │ │
│ │       [✓ Confirmed]      │ │
│ │ ──────────────────────── │ │
│ │ Sun 3 January 2027       │ │
│ │ 10:30 Dr Botha           │ │
│ │       Consultation       │ │
│ │       [Awaiting …]       │ │
│ └──────────────────────────┘ │
├──────────────────────────────┤
│  Home   Appointments  Profile│
└──────────────────────────────┘
```

## 7. Booking flow

Doctor, service, date, time, review, then receipt. Show the step ("Step 3 of 5") on the five choosing and review screens, and keep choices when going back. The progress bar shares the content width on every window size.

The review button reads **Request appointment**. The receipt reads **Request sent** and "The clinic will confirm your appointment."

## 8. Other roles

- **Doctor:** today's schedule as a time-ordered list, with pending requests at the top.
- **Administrator:** the overview groups links into panels, with permission filtering and empty groups hidden:
  - **Day to day:** Bookings, Working hours, Schedule exceptions, Blocked periods, Holidays
  - **Clinic setup:** Doctors, Services, Resources, Booking policy
  - **People and records:** Users, Roles & permissions, Privacy requests, Reports

  Panels stack on phones, use two columns on tablets and three on desktop. They contain link titles only: no numbers, arrows or descriptions. Other management screens use tables on wide displays and cards on phones.

Both use the same tokens and components.

## 9. States and wording

| State | Treatment | Example |
| --- | --- | --- |
| Loading | Progress indicator or skeletons shaped like the content, with an accessible label | "Loading appointments" |
| Empty | Short message, with an action where the screen has one | "No past appointments yet." |
| Offline | Banner with Retry, booking disabled | "You're offline. Connect to book." |
| Slot taken | Message, then refreshed slots | "That time was just booked. Choose another." |
| Error | Cause and next step | "We couldn't load doctors. Try again." |

Show times in clinic time, using the 24-hour clock, and label the time zone if the device differs.

## 10. Accessibility and motion

- Text contrast at least 4.5:1, control borders and icons at least 3:1.
- Every icon button and slot has a screen reader label, for example "10:30, Thursday 14 January, available".
- Visible focus for keyboard users.
- Touch targets at least 48 × 48 and layouts that survive 200% text scaling.
- Motion only in response to actions, 150 to 250 ms, and off when reduced motion is set.

## 11. Flutter implementation

Define the tokens once in `lib/app/theme/` as `ColorScheme`, `TextTheme` and `ThemeExtension` classes for status colours and spacing. Use Atkinson Hyperlegible Next for every text style. Widgets must not hard-code colours or sizes. Put shared components in `lib/core/widgets/`.
