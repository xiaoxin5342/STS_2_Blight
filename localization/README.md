# Blight Localization

This folder is the external localization source for the Blight mod.

## Folder Structure

- localization/eng/all.json
- localization/zhs/all.json
- localization/rus/all.json

Each language now uses a single JSON file.

## Loading behavior

1. English (eng/all.json) is loaded first as fallback.
2. Active language all.json is loaded next and overrides English keys.
3. BlightLocalization no longer contains in-code localization dictionaries.
4. If a key is still missing after fallback, BlightLocalization returns the missing fallback text.

## File format

all.json is a flat key-value map:

{
  "BLIGHT_BUTTON.title": "Blight Mode",
  "BLIGHT_BUTTON.description": "[color=red]Challenge escalating difficulty[/color]"
}
