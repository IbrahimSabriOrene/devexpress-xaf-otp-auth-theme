# CSS Index For AI Execution

This folder contains runtime CSS class indexes that AI tools can query before making style fixes.

## Build / refresh index

From repo root:

```bash
python "scripts/index_css_classes.py" --output-dir "DevexpressXAFBlazorOtp.Blazor.Server/css-class-index" "DevexpressXAFBlazorOtp.Blazor.Server/runtime_content_core_min_css_file" "DevexpressXAFBlazorOtp.Blazor.Server/runtime_content_global_css_file"
```

## Query for related classes

From repo root:

```bash
python "scripts/query_css_index.py" "checkbox" --top 25 --include-selectors
python "scripts/query_css_index.py" "search icon text edit" --top 30 --include-selectors
python "scripts/query_css_index.py" "sidebar hover nav item" --output json
```

## How to use with Cursor prompts

When asking AI to fix UI, include:

1. The UI symptom (`checkboxes look wrong`, `search icon white leak`).
2. A command hint:
   - `Run scripts/query_css_index.py for this symptom first and use the matched classes in your CSS overrides.`
3. Scope hint:
   - `Prefer overrides in site.css with high specificity, avoid editing runtime_content files.`

This makes AI execution deterministic and grounded in actual runtime selectors.
