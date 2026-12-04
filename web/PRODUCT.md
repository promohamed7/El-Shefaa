# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Stack

React 19 + Vite + TypeScript, plain CSS on top of the Wasla tokens (`brand/wasla`). Confirmed by the frontend developer (Mohamed Alaa).

## Users

People in Egypt, in five roles, all confirmed:

- **Patients and seekers** who need a medicine, a piece of medical equipment, blood, or a doctor's opinion, often for a family member (dependents).
- **Donors** who give unused, unexpired medicine and equipment, and **blood donors** who answer nearby hospital requests.
- **Volunteer doctors** (verified) who answer written questions and run booked sessions.
- **Partner pharmacies** (verified) that receive donated medicine, check it and hand it over.
- **An admin** who verifies doctors and partners, decides reports and manages account standing.

## Product Purpose

Wasla (وصلة, "a connection") connects people who have something with people who need it: spare medicine to the seeker who needs it, a blood donor to a hospital nearby, a patient to a doctor of the right specialty. Success is a completed handover, an answered question, a fulfilled blood request.

## Positioning

One free place for three kinds of help (donations, care, blood) with safety built into the mechanism: expiry and banned-substance checks on every listing, a 4-digit handover code, pharmacy verification, private prescriptions and health profiles, exact addresses shown only after a donor accepts.

## Operating Context

- The backend is the ASP.NET Core API in this repository (`src/`), documented in `README.md` and `docs/`. The frontend reads and writes only through it.
- Real-time: SignalR hubs for notifications and chat.
- Users are often on phones, sometimes under stress (a blood request, an emergency symptom).

## Capabilities and Constraints

- Every backend feature must be reachable from the UI.
- Emergency results (triage, questions, bookings) must show the 123 ambulance message first, before anything else.
- The backend returns English error messages and English enum values; the UI translates enums and shows server messages as detail.
- Known backend gaps the UI must work around: no "current user" endpoint (name is not in the token), no list of partner pharmacies (a donor types the pharmacy number), no image id on listings (photos cannot be removed from the UI), verification documents are submitted as an https link.
- The catalog (medicines, categories, ingredients and the banned list) is managed by admins from the UI; listings expose only a rounded area, so the map never shows an exact address.

## Brand Commitments

- Name and logo: Wasla / وصلة, from `brand/wasla` (identity rules in `brand/wasla/IDENTITY.md`). The identity is binding and used as-is.
- Interface in **Arabic and English**, with a language switch. Arabic is RTL and the default.
- The internal backend name `Shefaa` is never shown to users.

## Evidence on Hand

- Live counts from `GET /api/impact` and the shortage heatmap from `GET /api/shortages/heatmap`. No testimonials, partners or press exist; none may be invented.

## Product Principles

1. Safety before speed: warnings, codes and privacy rules are shown, never hidden.
2. One next step per screen: every view says what to do now.
3. Status is always a word, never a colour alone.
4. Private by default: what the backend keeps private stays out of view.

## Accessibility & Inclusion

Both themes, RTL and LTR, 44px targets, text never below 13px, reduced motion respected, contrast per the Wasla tokens.
