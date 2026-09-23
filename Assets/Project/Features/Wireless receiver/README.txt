Horror Radio System for Unity - v1.3 Clean Detection

Main cleanup:
- Removed RadioSignalZoneResolver component.
- RadioMonsterDetector is now the ONLY component that owns scan/range/zone settings.
- RadioSignalAudio only owns audio behavior.
- Three audio zones remain separate from Registration.

Default layout:
Detection 20m -> Weak
14m -> Medium
9m -> Strong
6m -> Registration

IMPORTANT when upgrading from v1.2:
Delete RadioSignalZoneResolver.cs and remove its component from the Radio GameObject.
Keep RadioSignalZone.cs (it is just an enum).

See Documentation/CLEAN_DETECTION_SETUP_AR.md.
