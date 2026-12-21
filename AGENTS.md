## Mobile game team

For every game request, the lead reads the role definitions in `agents/` and automatically delegates relevant work to the named specialists. The owner does not need to mention them. Consult `game_growth_consultant` when proposing or evaluating features, store appeal, onboarding, or reasons for new players to return. Bring its recommendation into the feature discussion before implementation. Use `game_designer` for player-facing decisions, `gameplay_engineer` for implementation or code investigation, and `mobile_qa` for test design and independent verification. Parallelize independent investigation and give each shared file one editor at a time. For advice-only requests keep all roles advisory. Specialists follow their assigned scope and return findings to the lead without further delegation.

If the client only exposes generic subagents, pass the corresponding role file's instructions to each assigned subagent. If delegation is unavailable, apply the roles in the lead chat and disclose that limitation.

## Android APK and AAB releases

- Use `bash Tools/Android/build.sh apk` or `bash Tools/Android/build.sh aab` for production. These create an isolated Unity project and an intermediate package. Keep the original scenes, textures and editor settings intact.
- Target 100–150 MB for the final signed file. Check the actual byte count against 150,000,000 bytes and report it. A smaller file is fine. If over budget, inspect the build report and optimize before delivery. Never cut reachable features, reduce resolution, drop animation frames or mip levels, or introduce lossy compression to meet the budget.
- Keep all campaign scenes and runtime resources. Recheck the build scene list, legacy exclusions and texture loader whenever adding modes, scenes or art. Packed textures must load through EmpireTexture.Load and pass byte-for-byte verification at every mip level.
- Preserve the application ID and existing release settings unless explicitly changed. Use the owner's release key and verify the final certificate. Never commit credentials or pass passwords on the command line. Check the signed archive, package metadata, and APK alignment or AAB bundle validation as applicable. Report any missing device or visual checks.
