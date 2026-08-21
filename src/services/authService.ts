import type { Provider } from "@supabase/supabase-js";
import { getSupabase } from "./supabaseService";

type SocialProvider = Extract<Provider, "google" | "kakao">;

const getRedirectUrl = (): string | undefined =>
  typeof window === "undefined" ? undefined : `${window.location.origin}/`;

const getOAuthOptions = (): Readonly<{ redirectTo?: string }> => {
  const redirectTo = getRedirectUrl();
  return redirectTo ? { redirectTo } : {};
};

const signInWithProvider = async (provider: SocialProvider) =>
  getSupabase().auth.signInWithOAuth({
    provider,
    options: getOAuthOptions(),
  });

export const signInWithGoogle = () => signInWithProvider("google");

export const signInWithKakao = () => signInWithProvider("kakao");

export const ensureGuestSession = async () => {
  const supabase = getSupabase();
  const { data: sessionData, error: sessionError } = await supabase.auth.getSession();
  if (sessionError) throw sessionError;
  if (sessionData.session) return sessionData.session;

  const { data, error } = await supabase.auth.signInAnonymously();
  if (error) throw error;
  if (!data.session) throw new Error("익명 게스트 세션을 만들지 못했습니다.");
  return data.session;
};

export const subscribeToAuth = (
  listener: (userId: string | null, isAnonymous: boolean) => void,
) => {
  const { data } = getSupabase().auth.onAuthStateChange((event, session) => {
    if (
      typeof window !== "undefined" &&
      event === "SIGNED_IN" &&
      window.location.hash.includes("access_token=")
    ) {
      window.history.replaceState(null, "", `${window.location.origin}/`);
    }
    listener(session?.user.id ?? null, session?.user.is_anonymous ?? false);
  });
  return () => data.subscription.unsubscribe();
};

/**
 * Links an OAuth identity to the current (typically anonymous guest) auth user.
 * Supabase keeps the current auth.users.id, so user_progress.user_id remains valid.
 */
export const linkAccountWithProvider = async (provider: SocialProvider) => {
  const { data: sessionData, error: sessionError } =
    await getSupabase().auth.getSession();

  if (sessionError) return { data: null, error: sessionError };
  if (!sessionData.session) {
    throw new Error("계정 연동 전에 게스트 세션이 필요합니다.");
  }

  return getSupabase().auth.linkIdentity({
    provider,
    options: getOAuthOptions(),
  });
};
