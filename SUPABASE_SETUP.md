# Coffee Town Supabase setup

1. Create a Supabase project and enable **Authentication → Providers → Anonymous Sign-Ins**.
2. Configure Google and Kakao OAuth providers and add `http://localhost:5173/auth/callback` plus the production callback URL to the redirect allow list.
3. Copy `.env.example` to `.env` and fill in the project URL and publishable/anon key.
4. Apply the database files with the Supabase CLI:

```bash
npx supabase login
npx supabase link --project-ref YOUR_PROJECT_REF
npx supabase db push
npx supabase db seed
```

The migration creates RLS-protected player tables and adds `user_progress`, `game_sessions`, and `session_orders` to the `supabase_realtime` publication. Never put a service-role key in `VITE_*` variables.

