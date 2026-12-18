# Seasons

The seasonal park landed in 0.1.19.0. The [README](../../README.md) covers the site options and the [repository guidance](../../.github/copilot-instructions.md) describes the artwork and personal settings.

## Open

- The maintainer chose Sunlit M on 2026-12-18. The logo and favicon change in 0.1.19.1 awaits review. The welcome page and header use `wwwroot/favicon.svg`. The PNG is a 32-pixel rendering of the same design. Both icon links use fingerprinted URLs.
- The park still needs checks on a real device with reduced motion enabled and in other browser engines. The motion switch and site setting were tested separately.

## Checked on 2026-12-18

- For 0.1.19.1 the solution built without warnings in a separate output directory and all 250 tests passed. Checked the 30-pixel welcome logo and 22-pixel demo header in light and dark modes. Inspected a 16-pixel rendering, verified that both icon URLs served the matching files and compared the SVG and PNG pixel for pixel at 32 pixels.
- For 0.1.19.0 the build, all 250 tests and `css:check` passed. Browser checks covered the seasons, both colour modes, narrow screens, the constellation breakpoint, About, saved preferences, the read-only demo and sign-out. Also checked the site with artwork disabled and with a fixed autumn and zero drifting leaves.

The [queue](../now.md) tracks the review.