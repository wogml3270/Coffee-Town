# Coffee Town Supabase setup

1. Create a Supabase project and enable **Authentication → Providers → Anonymous Sign-Ins**.
2. Configure OAuth for the native Unity build:

   - In **Google Cloud Console → OAuth client → Authorized redirect URIs**, add
     `https://YOUR_PROJECT_REF.supabase.co/auth/v1/callback`.
   - In **Kakao Developers → Kakao Login → Redirect URI**, add
     `https://YOUR_PROJECT_REF.supabase.co/auth/v1/callback`.
   - In **Supabase → Authentication → URL Configuration → Redirect URLs**, add
     `coffeetown://auth/callback`.
   - Keep the web URLs only if the legacy web build still needs them. The provider consoles redirect to
     Supabase first; Supabase then returns to the running Unity game through the `coffeetown` URL scheme.

   The macOS Unity build registers this URL scheme automatically in `Info.plist`. If the native redirect is
   missing from the Supabase allow list, Supabase falls back to the Site URL and opens the old website.
3. Copy `.env.example` to `.env` and fill in the project URL and publishable/anon key.
4. Apply the database files with the Supabase CLI:

```bash
npx supabase login
npx supabase link --project-ref YOUR_PROJECT_REF
npx supabase db push
npx supabase db seed
```

The migration creates RLS-protected player tables and adds `user_progress`, `game_sessions`, and `session_orders` to the `supabase_realtime` publication. Never put a service-role key in `VITE_*` variables.
