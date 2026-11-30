# TV2 - Build PC

Implement the PC builder, compatibility preview, saved builds, and add-on selector in this feature folder. Call the shared API client.

- `BuildPcPage` (route `/build-pc`): step-by-step part picker with a "compatible only" filter, real-time total (client sum, confirmed by `/build-pc/preview`), server compatibility issues per step, office/gaming suggestions, and saved builds for signed-in users. The current selection is kept in `localStorage` (`electroshop:build-pc`).
- `AddonSelector`: add-on services widget embedded in the product detail page. `onChange` returns `{ codes, surcharge, summary }`, matching the `addon` prop of TV3's add-to-cart button; the server re-prices it.
- `compatibility.ts` is only a UI pre-filter; the backend Builder is authoritative.
