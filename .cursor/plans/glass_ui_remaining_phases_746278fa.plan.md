---
name: Glass UI Remaining Phases
overview: Complete the remaining work as a comprehensive, official-extension-based XAF Blazor customization program, expanding beyond Phase 2 into full template coverage, deeper component/action customization, model-driven styling, and rigorous verification.
todos:
  - id: phase3-template-expansion
    content: Implement additional custom template contexts and register them via official XAF template hooks.
    status: completed
  - id: phase4-controller-depth
    content: Add specialized controllers for action controls, list/grid behaviors, and detail editor model customization.
    status: completed
  - id: phase5-model-driven-styling
    content: Extend Model.xafml action/layout CSS class mapping to support consistent glass styling from metadata.
    status: completed
  - id: phase6-loading-popup-refinement
    content: Refine popup/loading behavior to rely on lifecycle/event hooks and robust body/state class synchronization.
    status: completed
  - id: phase7-hardening-verification
    content: Run build/lint/smoke validation and finalize regression checklist with any remaining risk notes.
    status: completed
isProject: false
---

# Comprehensive Plan: Remaining Glass UI Phases (dxdocs + Subagents)

## Why This Plan Was Upgraded

The screenshot confirms major surfaces still render close to stock theme (especially grid shell, tabs, popup/load states). This revision is based on:

- Extensive dxdocs sweep across templates/actions/grid/loading/popup APIs.
- Parallel subagent findings for template insertion points, controller decomposition, and CSS coverage gaps.

## dxdocs Evidence Backbone

- **Template contexts and replacement strategy**
  - [Blazor Application Templates](https://docs.devexpress.com/eXpressAppFramework/403450)
  - [Template Customization](https://docs.devexpress.com/eXpressAppFramework/112696)
  - [Custom Blazor Application Template](https://docs.devexpress.com/eXpressAppFramework/403452)
- **Action containers and action-control customization**
  - [Action Containers](https://docs.devexpress.com/eXpressAppFramework/112610)
  - [ActionBase.CustomizeControl](https://docs.devexpress.com/eXpressAppFramework/DevExpress.ExpressApp.Actions.ActionBase.CustomizeControl)
  - [Customize Action Controls](https://docs.devexpress.com/eXpressAppFramework/113183)
- **Grid/List deep customization**
  - [DxGridModel Members](https://docs.devexpress.com/eXpressAppFramework/DevExpress.ExpressApp.Blazor.Editors.Models.DxGridModel._members)
  - [DxGridModel.CustomizeContextMenu](https://docs.devexpress.com/eXpressAppFramework/DevExpress.ExpressApp.Blazor.Editors.Models.DxGridModel.CustomizeContextMenu)
  - [DxGridModel.CustomizeDataRowEditor](https://docs.devexpress.com/eXpressAppFramework/DevExpress.ExpressApp.Blazor.Editors.Models.DxGridModel.CustomizeDataRowEditor)
- **Loading and popup lifecycle**
  - [Loading Panels / Splash Forms (ASP.NET Core Blazor)](https://docs.devexpress.com/eXpressAppFramework/404738)
  - [Adjust the Size and Style of Pop-up Dialogs](https://docs.devexpress.com/eXpressAppFramework/404014)

## Current Baseline

- Shell replacement exists in [BlazorApplication.cs](C:\Users\pc-1\source\repos\test-repos\DevexpressXAFBlazorOtp\DevexpressXAFBlazorOtp.Blazor.Server\BlazorApplication.cs), [GlassMainFormTemplate.cs](C:\Users\pc-1\source\repos\test-repos\DevexpressXAFBlazorOtp\DevexpressXAFBlazorOtp.Blazor.Server\Templates\GlassMainFormTemplate.cs), and [GlassShell.razor](C:\Users\pc-1\source\repos\test-repos\DevexpressXAFBlazorOtp\DevexpressXAFBlazorOtp.Blazor.Server\Templates\GlassShell.razor).
- Runtime style hooks exist in [GlassViewStylingController.cs](C:\Users\pc-1\source\repos\test-repos\DevexpressXAFBlazorOtp\DevexpressXAFBlazorOtp.Blazor.Server\Controllers\GlassViewStylingController.cs), [BlazorModule.cs](C:\Users\pc-1\source\repos\test-repos\DevexpressXAFBlazorOtp\DevexpressXAFBlazorOtp.Blazor.Server\BlazorModule.cs), [glass-theme.css](C:\Users\pc-1\source\repos\test-repos\DevexpressXAFBlazorOtp\DevexpressXAFBlazorOtp.Blazor.Server\wwwroot\css\glass-theme.css), [glass-theme.js](C:\Users\pc-1\source\repos\test-repos\DevexpressXAFBlazorOtp\DevexpressXAFBlazorOtp.Blazor.Server\wwwroot\js\glass-theme.js).

## High-Priority Visual Gap Backlog (From Screenshot + Audit)

- Tabbed MDI tabs are under-themed.
- Popup/dialog visuals are partly scoped under `.glass-main` and miss global popup roots.
- Loading indicators lack complete global styling coverage.
- Grid/list header/filter/group/pager/command areas are only partially skinned.
- Context menu container-level styling is incomplete.
- Detail editor variants (non-text editors, validation/disabled states) are incomplete.

## Phase 3: Template Context Expansion (Comprehensive)

- Expand `CreateDefaultTemplate` context coverage progressively in [BlazorApplication.cs](C:\Users\pc-1\source\repos\test-repos\DevexpressXAFBlazorOtp\DevexpressXAFBlazorOtp.Blazor.Server\BlazorApplication.cs):
  - `PopupWindow`
  - `NestedFrame`
  - `View` (detail/list container-specific behavior where appropriate)
- Keep fallback to `base.CreateDefaultTemplate(context)` for safety.
- Add dedicated template/component files under [Templates](C:\Users\pc-1\source\repos\test-repos\DevexpressXAFBlazorOtp\DevexpressXAFBlazorOtp.Blazor.Server\Templates).
- Preserve required action containers in each new template to prevent action disappearance.

## Phase 4: Controller Decomposition (Deep Runtime Customization)

- Split broad styling logic into focused controllers in [Controllers](C:\Users\pc-1\source\repos\test-repos\DevexpressXAFBlazorOtp\DevexpressXAFBlazorOtp.Blazor.Server\Controllers):
  - `BlazorGridStylingController` (`ListView` + `DxGridListEditor`)
  - `BlazorDetailEditorStylingController` (`DetailView`)
  - `ActionControlStylingController` (`ActionBase.CustomizeControl` type-safe branching)
  - `TemplateCssMarkerController` (window/template markers only)
- Keep OTP/auth business logic controllers in Module project:
  - [DevexpressXAFBlazorOtp.Module\Controllers](C:\Users\pc-1\source\repos\test-repos\DevexpressXAFBlazorOtp\DevexpressXAFBlazorOtp.Module\Controllers)

## Phase 5: Model-Driven Action/Layout Styling

- Extend [Model.xafml](C:\Users\pc-1\source\repos\test-repos\DevexpressXAFBlazorOtp\DevexpressXAFBlazorOtp.Blazor.Server\Model.xafml):
  - `ActionDesign` mapping where categories/placement need deterministic UI outcomes.
  - `CustomCSSClassName` assignment for actions/layout elements where supported.
- Align model-driven classes with runtime controller classes (no duplication/conflict).

## Phase 6: Popup and Loading Lifecycle Hardening

- Replace polling-heavy UI-state behavior with event/lifecycle-first hooks:
  - `CustomizeTemplate` for popup geometry and class contracts in [BlazorModule.cs](C:\Users\pc-1\source\repos\test-repos\DevexpressXAFBlazorOtp\DevexpressXAFBlazorOtp.Blazor.Server\BlazorModule.cs)
  - `PopupWindowShowAction.CustomizeTemplate` where popup-specific behavior is needed
  - `ILoadingIndicatorProvider.Hold/Release` for long-running controller actions
- Keep [glass-theme.js](C:\Users\pc-1\source\repos\test-repos\DevexpressXAFBlazorOtp\DevexpressXAFBlazorOtp.Blazor.Server\wwwroot\js\glass-theme.js) as a small bridge only.

## Phase 7: CSS Surface Completion and Visual Consistency

- Complete missing selectors in [glass-theme.css](C:\Users\pc-1\source\repos\test-repos\DevexpressXAFBlazorOtp\DevexpressXAFBlazorOtp.Blazor.Server\wwwroot\css\glass-theme.css):
  - tabbed MDI strip/items/active/hover
  - popup/dialog global roots and backdrop variants
  - loading panel and indicator variants
  - full grid/list surface set (header/filter/group/pager/command)
  - context menu containers/disabled/submenu/separators
  - detail editor variants and validation states

## Phase 8: Verification and Regression Guard

- Build + diagnostics pass.
- Manual smoke for:
  - navigation + tabbed MDI switching
  - CRUD + Save/SaveOptions/Close/Undo flows
  - context/inline/list actions
  - popup open/accept/cancel sequences
  - loading visibility correctness for async actions
- Dark/light mode and responsive breakpoints.

## Subagent-Orchestrated Workstreams

```mermaid
flowchart TD
    trackA[TrackATemplates] --> integrate[IntegrationPhase]
    trackB[TrackBControllers] --> integrate
    trackC[TrackCCSSCoverage] --> integrate
    integrate --> verify[Phase8Verification]
```



- **Track A (Templates):** context-specific templates + action container parity.
- **Track B (Controllers):** action/grid/detail/popup lifecycle controllers.
- **Track C (CSS):** complete selector coverage for all requested surfaces.

## Acceptance Criteria

- All requested surfaces are customized with official XAF/DevExpress extension points.
- No functional regression in security, navigation, actions, CRUD, or popup flows.
- Minimal reflection, explicit contracts, and maintainable CSS token architecture.
- Build succeeds and validation checklist is complete.

## Maximum-Speed Execution Mode (Added)

### Operating Principles

- Use **parallel subagents aggressively** for discovery, draft generation, and validation lanes.
- Keep a single integration lane to merge outputs fast and prevent collisions.
- Batch related edits by file-domain to reduce context switching.
- Run verification in parallel where independent (build, lint, UI checklist prep).

### Parallel Subagent Swarm Topology

```mermaid
flowchart TD
    orchestrator[OrchestratorAgent] --> lane1[Lane1TemplateContexts]
    orchestrator --> lane2[Lane2ControllerLayer]
    orchestrator --> lane3[Lane3CSSCoverage]
    orchestrator --> lane4[Lane4ModelMappings]
    orchestrator --> lane5[Lane5LoadingPopupLifecycle]
    lane1 --> merge[FastIntegrationGate]
    lane2 --> merge
    lane3 --> merge
    lane4 --> merge
    lane5 --> merge
    merge --> verifyFast[ParallelVerification]
```

### Lane Responsibilities

- **Lane 1 (Templates):** popup/nested/view context template scaffolding and action-container parity checks.
- **Lane 2 (Controllers):** split and implement focused controllers for actions, grid/list, detail editors, popup lifecycle.
- **Lane 3 (CSS):** complete the full glass selector matrix (tabs, popup roots, loading, grid surface internals, context menus, editor variants).
- **Lane 4 (Model):** action/layout metadata mappings in model files.
- **Lane 5 (Loading/Popup):** lifecycle-first loading/popup behavior and JS bridge minimization.

### Fastest Safe Cursor Workflow

- Use `@folder`/`@file` targeting to constrain each lane’s context.
- Use subagent exploration in parallel before each coding wave.
- Apply edits in grouped patches per file ownership domain.
- Re-run a short “diff sanity sweep” before each integration gate.
- Run quick compile checks at each gate; run full verification once per major wave.
- Maintain a strict “no overlapping file ownership across lanes” rule during active coding.

### Speed Guardrails (To Avoid Rework)

- No undocumented XAF internals, no generated/third-party edits.
- Keep all new hooks traceable to dxdocs-backed APIs.
- Prefer strongly typed APIs first; reflection only as guarded fallback.
- Preserve action categories/containers in every template context.
- Keep CSS tokenized and scoped; avoid uncontrolled global overrides.

### Throughput Milestones

- **Wave A:** Lane 1 + Lane 2 + Lane 3 parallel start, integrate.
- **Wave B:** Lane 4 + Lane 5 parallel, integrate.
- **Wave C:** verification and stabilization pass.

### Definition of “Super Fast Done”

- All lanes merged with no build break.
- Visual delta clearly improved across screenshot-priority gaps.
- Functional XAF flows intact after merged high-speed pass.

