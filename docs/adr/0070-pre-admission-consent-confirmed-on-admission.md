# ADR 0070 – Pre-admission consent, confirmed on admission

Status: accepted (release 0.53.0, 7 December 2026)

## Context
Lance (7 Dec 2026): the consent the patient signs at home is only an initial, preliminary consent. It must be gone through again with the
patient on admission, and the patient signs again. NZ law and professional standards (Code of Health and Disability Services Consumers'
Rights, rights 6 and 7; Medical Council statement on informed consent) put the responsibility on the clinician doing the procedure (surgeon
and anaesthetist each for their part), need time to decide, the right-6 information, a record of the discussion, the right to decline
students/observers and to decide about tissue, an interpreter where needed, and a delay when the patient is temporarily unable to consent.

## Decision
1. **Names:** a signed consent is the **pre-admission consent** (status Signed); **Confirmed on admission** (status Confirmed) is the new
   required step. Screens, PDF, journey and theatre checklist ("Consent confirmed on admission") use these words.
2. **Confirm on admission** (`ConsentService.ConfirmAsync(id, ConfirmInput)`): refused unless the patient is able to consent right now,
   every item in Consent › Settings › "Must be gone through on admission" is ticked (default = NZ right 6: condition, options incl. doing
   nothing, risks, recovery, costs, who / students / observers, tissue, questions answered; editable per country), the clinician doing the
   procedure is named, a note of the discussion is written, and the patient (or representative) signs again – drawn on screen (encrypted)
   or on a printed copy. Records who confirmed and when, observers agreed/declined, tissue wish, interpreter; ticks the theatre consent
   check; files the confirmed PDF (online: replaces the pre-admission copy; paper: beside the scan).
3. **Anaesthetist's own consent** (`ConfirmAnaestheticAsync`): name and note; flagged when the booking is a general anaesthetic or sedation
   and it is missing on the day.
4. **Time to decide:** a flag when the pre-admission consent was signed fewer than N days before the procedure (setting, default 1).
5. **Theatre:** the theatre list and day board warn "Consent not confirmed on admission" for arrived patients. Optional gate (off by
   default, Consent › Settings): `IBookingConfirmGate.CheckBeforeTheatreAsync` refuses "In theatre" until confirmed.
6. Withdrawal stays possible at any time before the procedure, including after confirmation.

## Not yet
Patient choices about observers/tissue on the home link; a separate anaesthetic information sheet; e-signature by the clinician.
