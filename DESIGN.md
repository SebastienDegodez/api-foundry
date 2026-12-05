# API Foundry design system

The few rules that give API Foundry one face: in its own page (standalone), in the README, in videos and slides.
Inside Microcks, Foundry is a guest: it wears Microcks' theme and language, and none of the colours below.

## Logo

The mark: a crucible pours molten metal onto an anvil, which leaves as an API (a network and a `}` brace). It says
what Foundry does: it casts raw material (contracts, scenarios, traffic) into datasets and contracts for Microcks.

| File (`docs/brand/`) | Use |
| --- | --- |
| `logo-light.svg`, `logo-dark.svg` | Full logo, mark above the name: README header, title slides |
| `lockup-light.svg`, `lockup-dark.svg` | Mark beside the name: top bars, narrow headers |
| `icon-light.svg`, `icon-dark.svg`, `icon-mono.svg`, `icon-mono-orange.svg` | Mark alone: avatars, app icons |
| `favicon.svg`, `favicon-dark.svg`, `favicon-mono.svg` | Simplified crucible and anvil for 16 to 64 px. `favicon.svg` is transparent and turns white in a dark browser theme; `favicon-dark.svg` sits on a marine tile |

- `-light` sits on a light background, `-dark` on marine or any dark one; `mono` where only one colour prints.
- Keep clear space around the mark of at least the height of the `}` dot; never under 24 px high (the favicon below).
- Do not recolour, stretch, outline, shadow or rotate it, and do not set the name in another font: the name is
  Montserrat (SIL OFL) converted to paths, so it needs no font.
- The name is **API Foundry**, two words, *API* bold. "Foundry" alone is fine in running text once the name is set.
- The standalone page draws the lockup with `currentColor` for the marine parts
  (`foundry-app/src/main/webui/src/brand/lockup.svg`), so one file serves both themes.

## Colours

| Token | Value | Role |
| --- | --- | --- |
| Marine | `#0A192F` | Ink on light; page on dark; the mark on light |
| Orange | `#FF5722` | The molten metal in the mark; the shell's focus ring. Never text on light: 3.2:1 on white. |
| Forged orange | `#B8360B` | Links and primary actions on light (5.9:1 with white) |
| Glowing orange | `#FF8A5C` | Links and primary actions on dark (7.6:1 on marine) |
| White | `#FFFFFF` | Surfaces on light; ink of the mark on dark |

Status colours (accepted, rejected, AI) and protocol colours (REST, GraphQL, events, gRPC, A2A, Microcks v2's `--proto-*` inside Microcks) keep their meaning in both themes and are not brand colours.

### Tokens, standalone only

`foundry-app/src/main/resources/META-INF/resources/brand.css` sets the `--foundry-*` tokens of the web component for
Foundry's own page. Microcks never loads it, so inside Microcks the Paper and Deep Ink tokens
(`theme/foundry-theme.css`) and Microcks' own variables apply.

| Token | Light | Dark |
| --- | --- | --- |
| `--foundry-page` | `#F4F6F9` | `#0A192F` |
| `--foundry-surface` | `#FFFFFF` | `#112138` |
| `--foundry-soft` | `#ECEFF4` | `#1A2B45` |
| `--foundry-line` | `#D9DEE6` | `#2A3C58` |
| `--foundry-ink` | `#0A192F` | `#E8EDF4` |
| `--foundry-muted` | `#4F5D70` | `#A3B0C2` |
| `--foundry-primary` / `-ink` | `#B8360B` / `#FFFFFF` | `#FF8A5C` / `#0A192F` |
| `--foundry-accent` | `#FF5722` | `#FF5722` |
| `--foundry-selected` | `#FFE8DF` | `#233756` |
| `--foundry-banner` / `-line` | `#E8EDF4` / `#C3CDDB` | `#172A45` / `#33507C` |

Ink, muted ink and primary stay at 4.5:1 or more (WCAG AA) on page, surface, soft and selected. `--foundry-accent`
serves the shell only; the component draws its focus ring with `--foundry-primary`.

## Type

- Interface: IBM Plex Sans, then the system sans-serif; code and payloads: IBM Plex Mono.
- The name in the logo: Montserrat Bold (*API*) and Medium (*Foundry*), as paths, never as live text.

## Images and videos

- Screenshots and videos show Foundry's own page, never Foundry inside Microcks, and never Microcks 1.x.
- Take them at 1440 px wide, device scale factor 2, light first, dark when it shows something more.
- Data on screen is fictitious (`acme-`, `payments-team`…): no customer name, no real token.
