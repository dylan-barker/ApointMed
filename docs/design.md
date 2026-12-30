# ApointMed Design Specification

Calm teal and white, soft rounded cards, and a patient home screen that leads with the next appointment. Applies to the Flutter app on mobile, tablet and desktop (in a web browser), and complements `frontend.md`.

## 1. Principles

1. **The next step is obvious.** Each screen has one primary button.
2. **Status is never a guess.** A request is not shown as a confirmed appointment.
3. **Calm over decoration.** White space, few colours, no gradients.
4. **Readable by everyone.** Large text, strong contrast and generous touch targets.

## 2. Colour

| Token | Light | Dark | Use |
| --- | --- | --- | --- |
| primary | `#0F6E6E` | `#5CC8C2` | Buttons, links, selected items |
| onPrimary | `#FFFFFF` | `#06302E` | Text on primary |
| primaryContainer | `#DDF0EE` | `#1D4442` | Next appointment card, selected chips |
| background | `#F5F9F9` | `#0F1918` | Screen background |
| surface | `#FFFFFF` | `#172322` | Cards, sheets, fields |
| textPrimary | `#17302F` | `#E4F0EF` | Headings and body |
| textSecondary | `#4F6665` | `#A3BAB8` | Supporting text |
| outline | `#6B8281` | `#718D8B` | Field and control borders |
| divider | `#DCE7E6` | `#2A3B3A` | Decorative separators |
| error | `#B3261E` | `#F2B8B5` | Errors and destructive actions |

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

Use **Atkinson Hyperlegible Next** for everything. Its distinct letter shapes help with names, times and dosage-like numbers. Bundle the font in `assets/fonts/`, with the system sans-serif as fallback.

| Style | Size / line height | Weight | Use |
| --- | --- | --- | --- |
| display | 32 / 40 | 700 | Appointment time on the home card |
| headline | 24 / 32 | 700 | Screen titles |
| title | 18 / 26 | 600 | Card titles, doctor names |
| body | 16 / 24 | 400 | Main text |
| label | 14 / 20 | 600 | Buttons, badges, chips |
| caption | 13 / 18 | 400 | Hints and metadata |

Use sentence case. Respect the device text size up to at least 200%.

## 4. Spacing and shape

- **Spacing:** 4, 8, 12, 16, 24, 32, 48. Screen margin 16, card padding 16, section gap 24.
- **Radius:** cards 16, buttons and fields 12, badges and chips fully rounded, bottom sheets 24 on top.
- **Elevation:** cards use one soft shadow (`#17302F` at 8%, blur 12, y 4). In dark mode use a 1 px divider border instead.
- **Touch targets:** at least 48 × 48.
- **Width:** forms and single columns stop at 600. Page content stops at 1200.

### Responsive layouts

Layout follows the window width, not the device type, so resizing and rotation work.

| | Mobile (under 600) | Tablet (600 to 1023) | Desktop (1024 and up) |
| --- | --- | --- | --- |
| Navigation | Bottom bar | Side rail | Permanent sidebar with labels |
| Margin / columns | 16 / 4 | 24 / 8 | 32 / 12 |
| Patient home | One column | Next appointment and Book, then Later below in two columns | Next appointment and Book on the left, Later on the right |
| Doctor list | One column | Two columns | Three columns with filters at the side |
| Date and time | Stacked | Calendar beside slots | Month calendar, slots and booking summary |
| Appointments | List, details on a new screen | List and details side by side | Table with details panel |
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
- **Appointment card:** date block on the left, then doctor, service, time and status badge.
- **Doctor card:** photo or initials, name, specialty, next available time.
- **Date selector:** horizontal week strip. Unavailable days are greyed, struck through and announced as unavailable.
- **Time slot chip:** grid grouped into Morning, Afternoon and Evening. Selected slots are filled and show a check.

## 6. Patient home

The sketch below shows mobile. Section 4 gives the tablet and desktop layouts.

The next appointment card is the one bold element: a `primaryContainer` fill with the time set in `display`.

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
