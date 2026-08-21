import { useEffect, useReducer, useRef, useState } from "react";
import { MergeBoard } from "./components/MergeBoard";
import { LoginModal } from "./components/LoginModal";
import { StartScreen } from "./components/StartScreen";
import { gameReducer } from "./engine/gameEngine";
import { processMoveOrMerge } from "./engine/mergeEngine";
import { ensureGuestSession, subscribeToAuth, toAuthUser } from "./services/authService";
import type { AuthUser } from "./services/authService";
import { createGameSession, syncGameSession } from "./services/gameSessionService";
import { subscribeToProgress } from "./services/realtimeService";
import { isSupabaseConfigured } from "./services/supabaseService";
import type { GameState, ItemId, Order, Position, Recipe } from "./types/game";

const labels: Readonly<Record<ItemId, string>> = { coffee_beans: "커피 원두", espresso_shot: "에스프레소 샷", milk: "우유", steamed_milk: "스팀 밀크", cafe_latte_hot: "카페라떼", hot_water: "뜨거운 물", cold_water: "차가운 물", sparkling_water: "탄산수", ice: "얼음", lemon_syrup: "레몬청", lemon_aide: "레몬 에이드", grapefruit_syrup: "자몽청", grapefruit_aide: "자몽 에이드", matcha_powder: "말차 파우더", matcha_latte: "말차 라떼" };
const recipes: readonly Recipe[] = [
  { inputs: ["espresso_shot", "steamed_milk"], result: "cafe_latte_hot", type: "RECIPE_COMBINE" },
  { inputs: ["lemon_syrup", "sparkling_water"], result: "lemon_aide", type: "RECIPE_COMBINE" },
  { inputs: ["grapefruit_syrup", "sparkling_water"], result: "grapefruit_aide", type: "RECIPE_COMBINE" },
  { inputs: ["matcha_powder", "steamed_milk"], result: "matcha_latte", type: "RECIPE_COMBINE" },
];
const orderItems = ["cafe_latte_hot", "matcha_latte", "grapefruit_aide", "lemon_aide"] as const;
const baseItems = ["espresso_shot", "steamed_milk", "matcha_powder", "grapefruit_syrup", "lemon_syrup", "sparkling_water"] as const;
const customers = ["민서", "도윤", "하린", "서준", "지우"] as const;
const makeOrder = (n: number): Order => { const itemId = orderItems[n % orderItems.length] ?? orderItems[0]; return { id: `order-${n}`, customerName: customers[n % customers.length] ?? "손님", itemId, reward: itemId === "matcha_latte" ? 280 : 350 }; };
const initialItems = ["espresso_shot", "steamed_milk", "matcha_powder", "steamed_milk", "grapefruit_syrup", "sparkling_water", "lemon_syrup", "sparkling_water", "coffee_beans"] as const;
const createInitialState = (): GameState => ({ phase: "start", remainingTimeSec: 300, gold: 0, level: 1, orders: [makeOrder(0), makeOrder(1), makeOrder(2)], grid: Array.from({ length: 6 }, (_, y) => Array.from({ length: 5 }, (_, x) => ({ x, y, itemId: initialItems[y * 5 + x] ?? null }))) });

export const App = () => {
  const [state, dispatch] = useReducer(gameReducer, undefined, createInitialState);
  const [loginOpen, setLoginOpen] = useState(false);
  const [authUser, setAuthUser] = useState<AuthUser | null>(null);
  const [authReady, setAuthReady] = useState(!isSupabaseConfigured());
  const userId = authUser?.id ?? null;
  const sequence = useRef(3);
  const sessionId = useRef<string | null>(null);
  const sessionCreating = useRef(false);

  useEffect(() => {
    if (!isSupabaseConfigured()) return;
    return subscribeToAuth((nextUser) => {
      setAuthUser(nextUser);
      setAuthReady(true);
    });
  }, []);

  useEffect(() => {
    if (!userId || !isSupabaseConfigured()) return;
    const unsubscribe = subscribeToProgress(userId, (payload) => {
      const progress = payload.new;
      if ("gold" in progress && typeof progress.gold === "number") {
        // Realtime is connected here; reducer hydration will be added with persistence UI.
      }
    });
    return () => { void unsubscribe(); };
  }, [userId]);

  useEffect(() => {
    if (!userId || state.phase !== "playing" || sessionId.current || sessionCreating.current || !isSupabaseConfigured()) return;
    sessionCreating.current = true;
    void createGameSession(userId, state)
      .then((id) => { sessionId.current = id; })
      .finally(() => { sessionCreating.current = false; });
  }, [state, userId]);

  useEffect(() => {
    if (!sessionId.current || !isSupabaseConfigured()) return;
    if (state.phase === "ended" || state.remainingTimeSec % 10 === 0) {
      void syncGameSession(sessionId.current, state);
    }
  }, [state]);
  useEffect(() => { if (state.phase !== "playing") return; const id = window.setInterval(() => dispatch({ type: "TICK" }), 1000); return () => window.clearInterval(id); }, [state.phase]);
  if (state.phase === "start") return <StartScreen authReady={authReady} currentUser={authUser} onPlayerStart={() => dispatch({ type: "START" })} onGuestStart={async () => {
    if (isSupabaseConfigured()) {
      try {
        const session = await ensureGuestSession();
        setAuthUser(toAuthUser(session.user));
      } catch (error) {
        const message = error instanceof Error ? error.message : "";
        if (!message.toLowerCase().includes("anonymous sign-ins are disabled")) throw error;
      }
    }
    dispatch({ type: "START" });
  }}/>;
  if (state.phase === "ended") return <main className="animate-screen-in grid min-h-dvh place-items-center bg-[#F8F5F0] px-5 text-center text-[#293A33]"><section className="animate-rise"><p className="text-xs font-bold tracking-[.2em] text-[#789180]">GUEST EXPERIENCE COMPLETE</p><h1 className="mt-2 text-4xl font-black">Coffee Town</h1><p className="mt-4 text-lg">획득 골드 <strong>{state.gold}</strong></p><p className="mt-3 text-sm leading-6 text-[#6F7B75]">로그인하면 카페 성장과 레시피를 저장하고<br/>이어서 플레이할 수 있어요.</p><button className="ui-button mt-7 min-h-14 w-full rounded-2xl bg-[#355E4D] px-8 font-bold text-white" onClick={() => setLoginOpen(true)} type="button">로그인하고 이어하기</button><button className="ui-button mt-3 min-h-12 w-full rounded-2xl border border-[#D8D8D2] bg-white px-8 font-bold" onClick={() => window.location.reload()} type="button">게스트로 다시 체험</button></section><LoginModal onClose={() => setLoginOpen(false)} open={loginOpen}/></main>;
  const move = (from: Position, to: Position) => { if (processMoveOrMerge(state, from, to, recipes) === state) return false; dispatch({ type: "MOVE_OR_MERGE", from, to, recipes }); return true; };
  const serve = (from: Position, orderId: string) => { const itemId = state.grid[from.y]?.[from.x]?.itemId; const order = state.orders.find((item) => item.id === orderId); if (!itemId || itemId !== order?.itemId) return false; dispatch({ type: "SERVE_ORDER", from, orderId, replacement: makeOrder(sequence.current++) }); return true; };
  const addItem = () => { if (!state.grid.flat().some((cell) => cell.itemId === null)) return false; dispatch({ type: "ADD_ITEM", itemId: baseItems[Math.floor(Math.random() * baseItems.length)] ?? baseItems[0] }); return true; };
  return <><MergeBoard itemLabels={labels} onAddItem={addItem} onLoginRequest={() => setLoginOpen(true)} onMove={move} onServe={serve} state={state}/><LoginModal mode={authUser?.isAnonymous ? "link" : "sign-in"} onClose={() => setLoginOpen(false)} open={loginOpen}/></>;
};
