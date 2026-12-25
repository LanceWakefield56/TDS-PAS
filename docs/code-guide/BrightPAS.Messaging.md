# BrightPAS.Messaging

<!-- Made by scripts/generate-docs.sh from the source code. Do not edit: change the note in the code instead. -->

[All projects](README.md)

Reads and writes HL7 v2 messages. No database.

## [Hl7/Hl7Message.cs](../../src/Platform/BrightPAS.Messaging/Hl7/Hl7Message.cs)

| Name | Kind | Note |
|---|---|---|
| Hl7Message | class | Minimal, tolerant HL7 v2 parser for inbound messages (ORU results etc.). Field numbers follow the HL7 standard: for MSH, MSH-1 is the field separator; for other segments field 1 is the first after the name. |
| Hl7Segment | class | One segment (line) of an HL7 v2 message, with its fields. |
| Hl7Exception | class | An HL7 message that cannot be read. |
| Mllp | class | MLLP framing: &lt;VT> message &lt;FS>&lt;CR>. |

## [MessageFile.cs](../../src/Platform/BrightPAS.Messaging/MessageFile.cs)

| Name | Kind | Note |
|---|---|---|
| FileItem | record | One item taken out of an imported file: where it came from (file, or file › entry in a ZIP) and its bytes. |
| MessageFile | class | Offline import (0.18.0): when a device or interface connection is down, its messages arrive as files – copied from a USB stick, exported to a network share or saved by the sending system. This class turns such files into the individual messages the live connection would have delivered, safely: ZIP archives are opened with entry-count and size limits (no zip bombs, no paths written to disk), HL7 files may hold many messages (one per MSH, with or without MLLP framing or FHS/BHS batch envelopes). |
