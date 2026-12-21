# Privacy Policy (draft)

> **Draft for review.** This is an engineering draft, not legal advice.
> Counsel must review it before launch, and `[placeholders]` must be filled.
> Effective date: [DATE]. Last updated: [DATE].

WiseClothes ("we", "us") provides a digital wardrobe app for web and mobile.
This policy explains what we collect, why, and the choices you have.

## Data we collect

- **Account data:** email, display name, password hash (BCrypt), locale,
  time zone, preferred city, size system, subscription tier.
- **Wardrobe content:** garment photos you upload, AI-generated cutouts and
  thumbnails, tags you confirm or correct, sizes, brands, notes.
- **Outfits and planning:** generated/manual outfits, calendar entries, and
  the weather snapshot saved with them (city you picked, temperature,
  condition).
- **Community content:** outfits you publish, captions, likes, saves.
- **Usage meters:** counts of successfully tagged scans and generated
  outfits (for plan limits), timestamps in your local time windows.
- **Billing data:** handled by Stripe; we store only your Stripe customer
  and subscription ids and Premium status. We never see card numbers.
- **Technical logs:** request logs with IP-derived rate limiting; no PII is
  written into application logs.

We do not collect precise GPS location: you choose a city for weather.
We do not ask for gender.

## How we use it

Provide the service (tagging, outfit generation, calendar, community),
enforce plan limits, process payments, secure accounts, and debug issues.
We do not sell personal data and do not use your photos to train models.

## Processors

- **Stripe** (billing), **Microsoft Azure** (blob storage; AI vision when
  enabled), **Open-Meteo** (weather by city coordinates), your database and
  hosting provider [HOST]. Each is bound by its own data terms.

## Retention and deletion

Account data and wardrobe content are kept while the account is active.
Deleting your account (Profile → Delete account) unpublishes community
posts, revokes sessions, and anonymizes the account record; uploads are
retained under the deleted-account marker until storage cleanup runs.
You can download a copy of your data anytime (Profile → Export my data).

## Your rights

Depending on where you live (e.g. US state laws, LGPD in Brazil, LFPDPPP in
Mexico) you may access, correct, export, or delete your data. In-app export
and deletion cover most requests; contact [PRIVACY EMAIL] for others.

## Children

The app is not directed to children under 13 (or the local minimum age).

## Contact

[COMPANY NAME], [ADDRESS] · [PRIVACY EMAIL]
