# Local TMP 3.0.7 fixes

This embedded copy overrides the registry package in this Unity project. It preserves Unity's existing package and license; no new font or shader is required.

`TMP_MaterialManager.cs` validates cached fallback materials before reuse and regenerates destroyed entries. Cleanup checks record identity, removes stale lookup IDs without dereferencing destroyed native objects, and destroys each record only once. This prevents the `TMP_SubMeshUI.AddSubTextObject` destroyed-material exception during scene or UI teardown/rebuild.

Keep these changes when upgrading or replacing the embedded package. Merely editing `Library/PackageCache` would lose the fix after Unity regenerates its cache.
