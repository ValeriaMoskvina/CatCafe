# CatCafe MVP specification

## Cafe visitors and cat interactions

- Cafe visitors may view the public cafe map and active cats.
- Only the authenticated owner of a cat may feed or pet that cat.
- Attempting to feed or pet another user's cat returns `403 Forbidden` with error code `Cat.NotOwner`.
- Feed and pet interactions also require the cat to be alive and respect the interaction cooldown.
