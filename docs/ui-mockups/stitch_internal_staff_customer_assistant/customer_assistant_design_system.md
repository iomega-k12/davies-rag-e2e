---
name: "Customer Assistant — Slate & Sage"
description: "Calm, warm-neutral internal workspace system pairing deep slate navy anchors, sage olive conversation accents, and terracotta primary triggers across light and dark modes."
---

## Overview

Customer Assistant is an internal workspace for support and account staff who need fast, reliable answers while working. The design language balances **Corporate / Modern** clarity with **Minimalist** restraint: warm alabaster surfaces reduce eye strain during long shifts, deep slate navy grounds navigation and headings, sage olive distinguishes outbound staff messages, and terracotta highlights primary creation actions.

## Colors

Derived from the reference workspace palette:
- **Primary (`#07212D` / `#1F3643` in light, `#B2CADA` in dark):** Deep slate navy for the navigation rail, primary headings, and high-emphasis controls.
- **Secondary (`#496730` in light, `#AED18F` in dark):** Sage olive for outbound staff message bubbles and active conversation cues.
- **Tertiary / Accent (`#E27A3F` / `#391300`):** Warm terracotta reserved for primary creation triggers such as "New chat" and subtle file/notification badges.
- **Surfaces:** Warm stone alabaster (`#FEF9F0`, `#F8F3EA`, `#FFFFFF`) in light mode and deep warm charcoal (`#15130F`, `#1D1C16`, `#21201A`) in dark mode — never pure `#000000`.
- **Semantic Status:** Success, warning, and error tokens are always paired with an explicit icon and label so status never relies on colour alone.

```yaml
colors:
  rail-navy: "#1F3643"
  sage-bubble: "#6F8F54"
  accent-terracotta: "#E27A3F"
  light:
    primary: "#07212D"
    on-primary: "#FFFFFF"
    primary-container: "#1F3643"
    on-primary-container: "#879FAF"
    secondary: "#496730"
    on-secondary: "#FFFFFF"
    secondary-container: "#CAEEA9"
    on-secondary-container: "#4F6D36"
    tertiary: "#391300"
    on-tertiary: "#FFFFFF"
    tertiary-container: "#5A2300"
    on-tertiary-container: "#E98044"
    error: "#BA1A1A"
    on-error: "#FFFFFF"
    error-container: "#FFDAD6"
    on-error-container: "#93000A"
    warning: "#8F4E00"
    on-warning: "#FFFFFF"
    warning-container: "#FFDCC1"
    on-warning-container: "#2E1500"
    success: "#2B6B28"
    on-success: "#FFFFFF"
    success-container: "#AEF4A0"
    on-success-container: "#002202"
    background: "#FEF9F0"
    on-background: "#1D1C16"
    surface: "#FEF9F0"
    surface-dim: "#DED9D1"
    surface-bright: "#FEF9F0"
    surface-container-lowest: "#FFFFFF"
    surface-container-low: "#F8F3EA"
    surface-container: "#F2EDE5"
    surface-container-high: "#EDE8DF"
    surface-container-highest: "#E7E2D9"
    on-surface: "#1D1C16"
    surface-variant: "#DFE3E7"
    on-surface-variant: "#42474B"
    outline: "#73787C"
    outline-variant: "#C3C7CB"
    inverse-surface: "#32302B"
    inverse-on-surface: "#F5F0E7"
    inverse-primary: "#B2CADA"
  dark:
    primary: "#B2CADA"
    on-primary: "#1C3340"
    primary-container: "#1F3643"
    on-primary-container: "#879FAF"
    secondary: "#AED18F"
    on-secondary: "#1C3706"
    secondary-container: "#34511D"
    on-secondary-container: "#A1C382"
    tertiary: "#FFB691"
    on-tertiary: "#552100"
    tertiary-container: "#5A2300"
    on-tertiary-container: "#E98044"
    error: "#FFB4AB"
    on-error: "#690005"
    error-container: "#93000A"
    on-error-container: "#FFDAD6"
    warning: "#FFB779"
    on-warning: "#4C2700"
    warning-container: "#6C3A00"
    on-warning-container: "#FFDCC1"
    success: "#92D787"
    on-success: "#003A05"
    success-container: "#0F5212"
    on-success-container: "#AEF4A0"
    background: "#15130F"
    on-background: "#E7E2D9"
    surface: "#15130F"
    surface-dim: "#15130F"
    surface-bright: "#3B3933"
    surface-container-lowest: "#0F0E0A"
    surface-container-low: "#1D1C16"
    surface-container: "#21201A"
    surface-container-high: "#2C2A24"
    surface-container-highest: "#36352F"
    on-surface: "#E7E2D9"
    surface-variant: "#42474B"
    on-surface-variant: "#C3C7CB"
    outline: "#8C9195"
    outline-variant: "#42474B"
    inverse-surface: "#E7E2D9"
    inverse-on-surface: "#32302B"
    inverse-primary: "#4B6170"
```

## Typography

**Wix Madefor Display** brings calm geometric clarity to screen headings and customer names, **Instrument Sans** delivers crisp legibility for conversation threads and form controls, and **Spline Sans Mono** handles staff IDs, timestamps, temperatures, and tool activity labels with `tabular-nums`.

```yaml
typography:
  display-lg:
    fontFamily: "Wix Madefor Display"
    fontSize: 36px
    fontWeight: 700
    lineHeight: 44px
    letterSpacing: -0.5px
  display-lg-mobile:
    fontFamily: "Wix Madefor Display"
    fontSize: 28px
    fontWeight: 700
    lineHeight: 34px
    letterSpacing: -0.25px
  headline-lg:
    fontFamily: "Wix Madefor Display"
    fontSize: 24px
    fontWeight: 600
    lineHeight: 32px
    letterSpacing: -0.2px
  headline-md:
    fontFamily: "Wix Madefor Display"
    fontSize: 20px
    fontWeight: 600
    lineHeight: 28px
    letterSpacing: -0.1px
  title-md:
    fontFamily: "Instrument Sans"
    fontSize: 16px
    fontWeight: 600
    lineHeight: 24px
    letterSpacing: 0px
  body-lg:
    fontFamily: "Instrument Sans"
    fontSize: 15px
    fontWeight: 400
    lineHeight: 22px
    letterSpacing: 0px
  body-md:
    fontFamily: "Instrument Sans"
    fontSize: 14px
    fontWeight: 400
    lineHeight: 20px
    letterSpacing: 0px
  body-sm:
    fontFamily: "Instrument Sans"
    fontSize: 12px
    fontWeight: 400
    lineHeight: 16px
    letterSpacing: 0.1px
  label-lg:
    fontFamily: "Instrument Sans"
    fontSize: 14px
    fontWeight: 600
    lineHeight: 20px
    letterSpacing: 0.1px
  label-sm:
    fontFamily: "Spline Sans Mono"
    fontSize: 12px
    fontWeight: 500
    lineHeight: 16px
    letterSpacing: 0.2px
```

## Layout & Spacing

Desktop (`1440px`) pairs a compact `64px` slate-navy navigation rail with a `280px` past-chats sidebar and a fluid conversation column bounded to `760px` (`max-w-3xl`) for comfortable reading. At `768px` (tablet) and `390px` (mobile), the sidebar collapses behind a header menu drawer, and the Preferences side panel expands to a full-screen sheet on mobile. Spacing follows a strict `4px` / `8px` grid.

```yaml
spacing:
  xs: 4px
  sm: 8px
  md: 16px
  lg: 24px
  xl: 32px
  2xl: 48px
```

## Elevation & Depth

Hierarchy relies on **tonal surface stepping** (`surface` → `surface-container-low` → `surface-container-lowest`) and subtle `1px` `outline-variant` borders. Active chat rows and the floating message composer use a soft, extra-diffused ambient shadow (`0 4px 20px rgba(7, 33, 45, 0.06)`) in light mode and crisp surface contrast in dark mode.

## Shapes

Generous, approachable corners (`12px`–`16px`) for message bubbles, customer cards, and the composer; `8px` for inputs and buttons; `9999px` pills for tool activity chips and the terracotta `+` new-chat trigger.

```yaml
rounded:
  sm: 6px
  DEFAULT: 8px
  md: 12px
  lg: 16px
  xl: 20px
  full: 9999px
```

## Motion & Micro-interaction

Motion is calm and purposeful. Interactive hover/focus transitions land in `120ms`, while the Preferences slide-over panel and mobile drawer enter in `240ms`. All animations respect `prefers-reduced-motion: reduce` by disabling transforms and falling back to instant state updates.

```yaml
motion:
  state-change:
    duration: 120ms
    delay: 0ms
    timingFunction: ease-out
  surface-enter:
    duration: 240ms
    delay: 0ms
    timingFunction: cubic-bezier(0.2, 0, 0, 1)
  surface-exit:
    duration: 160ms
    delay: 0ms
    timingFunction: cubic-bezier(0.3, 0, 1, 1)
```

## Voice & Content Strategy

- **Tone:** Calm, direct, and helpful — written for busy internal staff, never chatty or promotional.
- **Capitalisation:** Sentence case for headings, buttons, and tool status labels (`"Checking weather"`, `"New chat"`, `"Switch user"`).
- **Tool Transparency:** Always map internal tool names to plain-English actions (`"Looked up customers"`, `"Checking weather"`, `"Saved preference"`).
- **Errors:** State what failed concisely, keep the message composer usable, and provide an inline **Retry** button.

## Components

Component implementations live as individual HTML sticker sheet files in
`components/`. Each file contains the canonical, styled HTML components with
`<!-- COMPONENT: name -->` comment markers. Read each file before use.

- **Badge** → `@components/badge.html` — `badge-numeric`, `badge-dot`
- **Button** → `@components/button.html` — `button-primary`, `button-icon`, `button-with-icon`
- **Card** → `@components/card.html` — `card-elevated`, `card-action`, `card-interactive`, `card-interactive-2`
- **Input Field** → `@components/input-field.html` — `input-field-text`, `input-field-icon`
