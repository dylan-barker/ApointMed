# ApointMed Design Specification

Warm paper, pine ink and clay accents, with editorial serif display type and a patient home screen that leads with the next appointment. Applies to the Flutter app on mobile, tablet and desktop (in a web browser), and complements `frontend.md`.

## 1. Principles

1. **The next step is obvious.** Each screen has one primary button.
2. **Status is never a guess.** A request is not shown as a confirmed appointment.
3. **Calm with character.** Warm paper, few colours, no gradients, and one deliberate editorial gesture per screen.
4. **Readable by everyone.** Large text, strong contrast and generous touch targets.

## 2. Colour

| Token | Light | Dark | Use |
| --- | --- | --- | --- |
| primary | `#234E3F` | `#A9CDB5` | Buttons, links, selected items |
| onPrimary | `#FFFDF6` | `#0D2419` | Text on primary |
| primaryContainer | `#DCE8DC` | `#274236` | Quiet fills and selected surfaces |
| background | `#F3EEE2` | `#101713` | Screen background |
| surface | `#FCF9F2` | `#17211C` | Cards, sheets, fields |
| textPrimary | `#1C2722` | `#ECE7DB` | Headings and body |
| textSecondary | `#54615A` | `#B4BCB2` | Supporting text |
| outline | `#7A857C` | `#87948A` | Field and control borders |
| divider | `#D9D0BF` | `#324139` | Card borders and separators |
| error | `#A5341F` | `#F2B4A4` | Errors and destructive actions |

Brand constants stay the same in both modes: pine `#17372D`, paper-on-pine `#F4EFE2` and clay `#A64B2A`. Use them for the side rail, the wide auth panel and the patient home hero card. Clay is the accent: rules, index numbers, selected rail indicators and editorial dots. Never place body text directly on a decorative panel without checking contrast.

### Status badges

Every badge shows an icon and a word, so colour is never the only signal.

| Status | Label | Icon | Light text / fill | Dark text / fill |
| --- | --- | --- | --- | --- |
| Pending | Awaiting confirmation | hourglass | `#7A4F00` / `#FFF1CC` | `#FFD98A` / `#3D2E05` |
| Confirmed | Confirmed | check circle | `#0B5D3B` / `#DDF3E7` | `#9FE0BC` / `#0F3525` |
| Cancelled | Cancelled | cross circle | `#8C1D18` / `#FCE4E2` | `#FFB4AB` / `#46201D` |
| Completed | Completed | double check | `#1D4E89` / `#E1EDFB` | `#B5D3FF` / `#152C47` |
| NoShow | Missed | person off | `#5B3A78` / `#F0E6F7` | `#DCC2F0` / `#33223F` |

An expired request shows as Cancelled with the line "The request expired before it was confirmed."

## 3. Typography

Use **Fraunces** for display and headings and **Atkinson Hyperlegible Next** for interface text. Fraunces gives screen titles and appointment times an editorial voice; Atkinson's distinct letter shapes keep names, times and dosage-like numbers easy to read. Bundle both in `assets/fonts/`, with the system sans-serif as fallback.

| Style | Size / line height | Weight | Use |
| --- | --- | --- | --- |
| display | 40 / 44 | 600 | Appointment time on the home card, auth panel statement |
| headline | 28 / 34 | 600 | Screen titles |
| title | 20 / 26 | 600 | Card titles, doctor names |
| body | 16 / 25 | 400 | Main text |
| label | 14 / 20 | 700 | Buttons, badges, chips |
| caption | 13 / 18 | 400 | Hints and metadata |

Use sentence case. Respect the device text size up to at least 200%.

## 4. Spacing and shape

- **Spacing:** 4, 8, 12, 16, 24, 32, 48. Screen margin 16, card padding 16, section gap 24.
- **Radius:** cards 6, buttons and fields 4, badges 4, bottom sheets 20 on top.
- **Elevation:** no resting shadow. Cards use a 1 px divider border; focus uses a 2 px primary border. Bottom sheets and dialogs use the same radius language.
- **Touch targets:** at least 48 × 48.
- **Width:** forms and single columns stop at 600. Page content stops at 1200.

### Responsive layouts

Layout follows the window width, not the device type, so resizing and rotation work.

| | Mobile (under 600) | Tablet (600 to 1023) | Desktop (1024 and up) |
| --- | --- | --- | --- |
| Navigation | Paper bottom bar with clay selection | Compact pine rail | Paper top bar: brand left, page links with clay underline, theme and sign-out right |
| Margin / columns | 16 / 4 | 24 / 8 | 32 / 12 |
| Patient home | One column | Next appointment and Book, then Later below in two columns | Next appointment and Book on the left, Later on the right |
| Doctor list | One column | Two columns | Three columns with filters at the side |
| Date and time | Stacked | Calendar beside slots | Month calendar, slots and booking summary |
| Appointments | Month calendar, then day cards | Month calendar, then day cards | Month calendar beside day cards; past keeps table and details |
| Admin | Cards | Compact table | Full table with filters |
| Dialogs and sheets | Bottom sheet | Centred dialog | Centred dialog or side panel |

Desktop also needs hover states, full keyboard navigation, a logical tab order, Esc to close dialogs and visible scrollbars. Touch targets stay at least 48 on touch screens.

```
Desktop patient home
┌──────────┬─────────────────────────────┬──────────────────┐
│ Home     │ Hello, Thandi               │ Later            │
│ Appts    │ ┌─────────────────────────┐ │ 2 Feb, Dr Botha  │
│ Profile  │ │ Thu 14 January   10:30  │ │ [Awaiting]       │
│          │ │ Dr Naidoo  [✓Confirmed] │ │                  │
│          │ └─────────────────────────┘ │                  │
│          │ [ Book appointment ]        │                  │
└──────────┴─────────────────────────────┴──────────────────┘
```

## 5. Components

- **Primary button:** filled, 52 high, full width on phones. Shows a spinner and is disabled while sending.
- **Secondary button:** outlined. Destructive actions use error colour and a confirmation dialog.
- **Field:** label above, outline border, error message below with an icon.
- **Auth screens:** stacked wordmark and form on small screens; from 900 px wide, a pine editorial panel sits beside the form.
- **Appointment card:** date block on the left, then doctor, service, time and a rectangular status stamp. Cards inside a selected-day panel omit the date block because the panel heading already shows it.
- **Appointment calendar:** Monday-first month grid. Days with appointments carry a clay dot, the selected day fills with primary, and today has a clay outline. Prev/next arrows change the month. Selecting a day shows its cards below on small screens or beside it on wide screens; a day with no bookings shows a short empty card. Screen readers announce the full date, appointment count and selected state.
- **Tabs:** compact and left-aligned, with a label-width clay underline. Do not stretch tab indicators across the page.
- **Doctor card:** photo or initials, name, specialty, next available time.
- **Date selector:** horizontal week strip. Unavailable days are greyed, struck through and announced as unavailable.
- **Time slot chip:** grid grouped into Morning, Afternoon and Evening. Selected slots are filled and show a check.

## 6. Patient home

The sketch below shows mobile. Section 4 gives the tablet and desktop layouts.

The next appointment card is the one bold element: a pine fill with paper text, the time set in Fraunces `display` and a clay dot as the accent.

```
┌──────────────────────────────┐
│ Hello, Thandi          (TM)  │
│                              │
│ ┌──────────────────────────┐ │
│ │ Thu 14 January           │ │
│ │ 10:30                    │ │
│ │ Dr Naidoo, consultation  │ │
│ │ [✓ Confirmed]            │ │
│ │ View details             │ │
│ └──────────────────────────┘ │
│                              │
│ [     Book appointment     ] │
│                              │
│ Later                        │
│ ▢ 2 Feb, Dr Botha  Awaiting  │
├──────────────────────────────┤
│  Home   Appointments  Profile│
└──────────────────────────────┘
```

- The card shows the nearest upcoming booking, Pending or Confirmed, with its true badge.
- With no booking, show "You have no upcoming appointments" above the same button.
- "Later" lists up to three more bookings.
- Let headings and spacing carry the hierarchy. Avoid uppercase kicker labels and rule-plus-caption decoration; the clay accent is for state, selection and structure.

## 7. Booking flow

Doctor, service, date, time, review, then receipt. Show the step ("Step 3 of 5") on the five choosing and review screens, and keep choices when going back.

The review button reads **Request appointment**. The receipt reads **Request sent** and "The clinic will confirm your appointment."

## 8. Other roles

- **Doctor:** today's schedule as a time-ordered list, with pending requests at the top.
- **Administrator:** a simple menu of management screens, using tables on wide displays and cards on phones.

Both use the same tokens and components.

## 9. States and wording

| State | Treatment | Example |
| --- | --- | --- |
| Loading | Skeletons shaped like the content | |
| Empty | Short message and one action | "No past appointments yet." |
| Offline | Banner with Retry, booking disabled | "You're offline. Connect to book." |
| Slot taken | Message, then refreshed slots | "That time was just booked. Choose another." |
| Error | Cause and next step | "We couldn't load doctors. Try again." |

Show times in clinic time, using the 24-hour clock, and label the time zone if the device differs.

## 10. Accessibility and motion

- Text contrast at least 4.5:1, control borders and icons at least 3:1.
- Every icon button and slot has a screen reader label, for example "10:30, Thursday 14 January, available".
- Visible focus for keyboard users.
- Motion only in response to actions, 150 to 250 ms, and off when reduced motion is set.

## 11. Flutter implementation

Define the tokens once in `lib/app/theme/` as `ColorScheme`, `TextTheme` and `ThemeExtension` classes for status colours and spacing. Widgets must not hard-code colours or sizes. Put shared components in `lib/core/widgets/`.
