import { useState } from "react";
import { signInWithGoogle, signInWithKakao } from "../services/authService";

type StartScreenProps = Readonly<{ onGuestStart: () => Promise<void> | void }>;

export const StartScreen = ({ onGuestStart }: StartScreenProps) => {
  const [message, setMessage] = useState<string | null>(null);
  const [guestPending, setGuestPending] = useState(false);

  const socialLogin = async (provider: "kakao" | "google") => {
    setMessage(null);
    try {
      const result = provider === "kakao" ? await signInWithKakao() : await signInWithGoogle();
      if (result.error) setMessage(result.error.message);
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "로그인 설정을 확인해 주세요.");
    }
  };

  const startGuest = async () => {
    setGuestPending(true);
    setMessage(null);
    try {
      await onGuestStart();
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "게스트 세션을 시작하지 못했습니다.");
    } finally {
      setGuestPending(false);
    }
  };

  return (
    <main className="animate-screen-in flex min-h-dvh items-center justify-center bg-[#F8F5F0] px-5 py-10">
      <section className="w-full max-w-sm text-center">
        <div className="animate-float mx-auto mb-8 grid size-28 place-items-center rounded-[2rem] bg-[#DCEBE2] shadow-[0_18px_45px_rgba(71,91,78,.16)]">
          <svg viewBox="0 0 96 96" className="size-20" aria-hidden="true">
            <path d="M21 35h48v29c0 12-10 20-24 20S21 76 21 64V35Z" fill="#FFFDF9" stroke="#35584A" strokeWidth="4"/>
            <path d="M69 43h7c13 0 13 22 0 22h-7" fill="none" stroke="#35584A" strokeWidth="5"/>
            <ellipse cx="45" cy="35" rx="24" ry="9" fill="#A87560" stroke="#35584A" strokeWidth="4"/>
            <path d="M35 13c-7 7 5 10-1 17M51 10c-7 8 6 11 0 20" fill="none" stroke="#7EAB90" strokeWidth="4" strokeLinecap="round"/>
          </svg>
        </div>
        <p className="animate-rise mb-2 text-xs font-bold tracking-[.28em] text-[#6E8C7A]">YOUR EVERYDAY CAFE</p>
        <h1 className="animate-rise-delay text-4xl font-black tracking-[-.045em] text-[#283E35]">Coffee Town</h1>
        <p className="mx-auto mt-5 max-w-xs text-sm leading-6 text-[#68736D]">재료를 합치고, 주문을 완성하고,<br/>짧은 이동 시간을 나만의 카페로 채워보세요.</p>

        <div className="animate-rise-late mt-10 space-y-3">
          <button className="ui-button min-h-14 w-full rounded-2xl bg-[#355E4D] px-5 font-bold text-white shadow-[0_8px_20px_rgba(53,94,77,.2)] disabled:opacity-60" disabled={guestPending} onClick={() => void startGuest()} type="button">{guestPending ? "게스트 세션 준비 중..." : "게스트로 5분 체험하기"}</button>
          <div className="flex items-center gap-3 py-1"><span className="h-px flex-1 bg-[#DED9D1]"/><span className="text-[11px] font-semibold text-[#8A948F]">로그인하면 진행 상황을 저장할 수 있어요</span><span className="h-px flex-1 bg-[#DED9D1]"/></div>
          <button className="ui-button min-h-13 w-full rounded-2xl bg-[#FEE500] px-5 font-bold text-[#302E27]" onClick={() => void socialLogin("kakao")} type="button">카카오 1클릭 로그인</button>
          <button className="ui-button min-h-13 w-full rounded-2xl border border-[#D8D8D8] bg-white px-5 font-bold text-[#3F4542]" onClick={() => void socialLogin("google")} type="button">Google로 로그인</button>
        </div>
        {message ? <p className="mt-4 rounded-xl bg-[#FFF0ED] p-3 text-sm text-[#A14F43]" role="alert">{message}</p> : null}
      </section>
    </main>
  );
};
