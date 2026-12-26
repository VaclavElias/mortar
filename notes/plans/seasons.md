# Seasons

The seasonal park landed in 0.1.19.0. The [README](../../README.md) covers the site options and the artwork and the personal settings are described beside their code: `SeasonArt`, `SeasonPicker`, the components of `Components/Seasons`, `UserSettings.SeasonOn` and `wwwroot/seasons/park.css`.

The maintainer chose Sunlit M on 2026-12-18, and the logo and favicon changed with it in 0.1.19.1. The welcome page and header use `wwwroot/favicon.svg`. The PNG is a 32-pixel rendering of the same design. Both icon links use fingerprinted URLs.

## Open

- The park still needs checks on a real device with reduced motion enabled and in other browser engines. The motion switch and site setting were tested separately.

## Sky and footer in 0.2.4.0

Built on 2026-12-25 and reviewed by the maintainer the same day.

- The leaf, moon and sun share a centre line. The switch's SVG no longer picks up extra space from the text baseline.
- In every season a comet crosses the welcome sky, fainter by day. It travels for 27 seconds and rests for 27. Two meteors streak past at night on separate timers. The signed-in footer repeats these effects at a smaller scale behind the trees.
- Daytime flocks of three and five take turns crossing the welcome page. Each bird beats its wings and glides. A blue emperor dragonfly hovers and darts over the summer meadow. Fireflies take over at night.
- The park uses inline SVG and CSS. Browsers without curved motion paths get a straight crossing. A still daytime scene keeps the first three birds in place.

The solution built without warnings in a separate output directory, all 314 tests passed and `npm run css:check` passed. Browser checks used a disposable LocalDB database and covered the four seasons, light and dark, Motion off, None, the welcome page and the signed-in demo. Checked the phone layout at 390 × 844 and the higher arc above the headline at 1024 × 600. With `Season:DriftingLeaves=0`, the birds and wings stayed still and the night sky and demo footer had no trails. The real-device and other-browser checks above remain open.

## Checked on 2026-12-18

- For 0.1.19.1 the solution built without warnings in a separate output directory and all 250 tests passed. Checked the 30-pixel welcome logo and 22-pixel demo header in light and dark modes. Inspected a 16-pixel rendering, verified that both icon URLs served the matching files and compared the SVG and PNG pixel for pixel at 32 pixels.
- For 0.1.19.0 the build, all 250 tests and `css:check` passed. Browser checks covered the seasons, both colour modes, narrow screens, the constellation breakpoint, About, saved preferences, the read-only demo and sign-out. Also checked the site with artwork disabled and with a fixed autumn and zero drifting leaves.

All of it is reviewed and committed.