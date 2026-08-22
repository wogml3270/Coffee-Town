# Coffee Town Supabase setup

1. Create a Supabase project and enable **Authentication → Providers → Anonymous Sign-Ins**.
2. Configure OAuth for the native Unity build:

   - In **Google Cloud Console → OAuth client → Authorized redirect URIs**, add
     `https://YOUR_PROJECT_REF.supabase.co/auth/v1/callback`.
   - In **Kakao Developers → Kakao Login → Redirect URI**, add
     `https://YOUR_PROJECT_REF.supabase.co/auth/v1/callback`.
   - In **Supabase → Authentication → URL Configuration → Redirect URLs**, add
     `coffeetown://auth/callback`.
   - To test OAuth while running inside the Unity Editor, also add the exact URL
     `http://127.0.0.1:54321/auth/callback`. The Editor cannot receive the app's
     `coffeetown://` URL scheme, so Coffee Town uses a temporary local callback bridge in Play Mode.
   - For the Vercel web build, also add
     `https://coffee-town-pink.vercel.app/auth/callback`.
   - For local Vite testing, also add
     `http://localhost:5173/auth/callback`.
   - Keep the web URLs only if the legacy web build still needs them. The provider consoles redirect to
     Supabase first; Supabase then returns to the running Unity game through the `coffeetown` URL scheme.

   The macOS Unity build registers this URL scheme automatically in `Info.plist`. If the native redirect is
   missing from the Supabase allow list, Supabase falls back to the Site URL and opens the old website.

   Kakao Developers and Google Cloud Console must continue to use Supabase's provider callback
   (`https://YOUR_PROJECT_REF.supabase.co/auth/v1/callback`). Do not register the custom app scheme
   there. Supabase receives the provider callback first and then forwards to the web callback or
   `coffeetown://` deep link selected by the client.
3. Copy `.env.example` to `.env` and fill in the project URL and publishable/anon key.
4. Apply the database files with the Supabase CLI:

```bash
npx supabase login
npx supabase link --project-ref YOUR_PROJECT_REF
npx supabase db push
npx supabase db seed
```

The migration creates RLS-protected player tables and adds `user_progress`, `game_sessions`, and `session_orders` to the `supabase_realtime` publication. Never put a service-role key in `VITE_*` variables.
