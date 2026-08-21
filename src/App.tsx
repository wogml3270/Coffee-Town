import { useEffect, useReducer, useRef, useState } from "react";
import { MergeBoard } from "./components/MergeBoard";
import { CafeHub } from "./components/CafeHub";
import type { UpgradeDefinition } from "./components/CafeHub";
import { LoginModal } from "./components/LoginModal";
import { StartScreen } from "./components/StartScreen";
import { gameReducer } from "./engine/gameEngine";
import { processMoveOrMerge } from "./engine/mergeEngine";
import { ensureGuestSession, signOut, subscribeToAuth, toAuthUser } from "./services/authService";
import type { AuthUser } from "./services/authService";
import { createGameSession, syncGameSession } from "./services/gameSessionService";
import { subscribeToProgress } from "./services/realtimeService";
import { loadPlayerProgress, persistPlayerProgress, persistUpgrade } from "./services/progressionService";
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
const makeOrder = (n: number): Order => { const itemId = orderItems[n % orderItems.length] ?? orderItems[0]; return { id: `order-${n}`, customerName: customers[n % customers.length] ?? "손님", itemId, reward: itemId === "matcha_latte" ? 280 : 350, rewardXp: itemId === "matcha_latte" ? 28 : 35 }; };
const initialItems = ["espresso_shot", "steamed_milk", "matcha_powder", "steamed_milk", "grapefruit_syrup", "sparkling_water", "lemon_syrup", "sparkling_water", "coffee_beans"] as const;
const upgradeDefinitions: readonly UpgradeDefinition[] = [
  { id: "grinder_speed", name: "고속 그라인더", description: "재료 드롭의 원두 등장 확률을 높입니다.", baseCost: 300, maxLevel: 5, unlockLevel: 1 },
  { id: "espresso_speed", name: "고압 추출", description: "커피 주문의 기본 보상을 강화합니다.", baseCost: 450, maxLevel: 5, unlockLevel: 1 },
  { id: "steam_speed", name: "파워 스팀", description: "우유 기반 메뉴의 보상을 강화합니다.", baseCost: 500, maxLevel: 5, unlockLevel: 2 },
  { id: "inventory_storage", name: "대형 냉장고", description: "카페 재료 보관 한도를 늘립니다.", baseCost: 600, maxLevel: 5, unlockLevel: 3 },
  { id: "tip_bonus", name: "단골 서비스", description: "모든 주문에서 받는 골드 팁을 높입니다.", baseCost: 700, maxLevel: 5, unlockLevel: 3 },
  { id: "guest_patience", name: "편안한 대기 공간", description: "손님 주문의 제한 시간을 늘립니다.", baseCost: 800, maxLevel: 5, unlockLevel: 4 },
];
const createInitialState = (): GameState => ({ phase: "start", remainingTimeSec: 300, gold: 0, xp: 0, level: 1, orders: [makeOrder(0), makeOrder(1), makeOrder(2)], grid: Array.from({ length: 6 }, (_, y) => Array.from({ length: 5 }, (_, x) => ({ x, y, itemId: initialItems[y * 5 + x] ?? null }))) });

export const App = () => {
  const [state, dispatch] = useReducer(gameReducer, undefined, createInitialState);
  const [loginOpen, setLoginOpen] = useState(false);
  const [authUser, setAuthUser] = useState<AuthUser | null>(null);
  const [authReady, setAuthReady] = useState(!isSupabaseConfigured());
  const [upgrades, setUpgrades] = useState<Readonly<Record<string, number>>>({});
  const [progressReady, setProgressReady] = useState(false);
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
    if (!userId || authUser?.isAnonymous || !isSupabaseConfigured()) {
      setProgressReady(true);
      return;
    }
    setProgressReady(false);
    void loadPlayerProgress(userId)
      .then(({ progress, upgrades: savedUpgrades }) => {
        dispatch({ type: "HYDRATE_PROGRESS", gold: progress.gold, xp: progress.xp, level: progress.level });
        setUpgrades(Object.fromEntries(savedUpgrades.map((upgrade) => [upgrade.upgradeId, upgrade.level])));
      })
      .catch(() => setUpgrades({}))
      .finally(() => setProgressReady(true));
  }, [authUser?.isAnonymous, userId]);

  useEffect(() => {
    if (!userId || !isSupabaseConfigured()) return;
    const unsubscribe = subscribeToProgress(userId, (payload) => {
      const progress = payload.new;
      if (
        "gold" in progress && typeof progress.gold === "number" &&
        "xp" in progress && typeof progress.xp === "number" &&
        "level" in progress && typeof progress.level === "number"
      ) {
        dispatch({ type: "HYDRATE_PROGRESS", gold: progress.gold, xp: progress.xp, level: progress.level });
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
  if (state.phase === "start" && authUser && !authUser.isAnonymous) return <CafeHub user={authUser} gold={state.gold} xp={state.xp} level={state.level} upgrades={upgrades} upgradeDefinitions={upgradeDefinitions} onStart={() => dispatch({ type: "START" })} onBuyUpgrade={async (upgrade) => {
    const currentLevel = upgrades[upgrade.id] ?? 0;
    const cost = Math.round(upgrade.baseCost * 1.7 ** currentLevel);
    if (!userId || state.gold < cost || currentLevel >= upgrade.maxLevel || state.level < upgrade.unlockLevel) throw new Error("업그레이드 조건을 충족하지 못했습니다.");
    const nextLevel = currentLevel + 1;
    await persistUpgrade(userId, upgrade.id, nextLevel);
    await persistPlayerProgress(userId, { gold: state.gold - cost, xp: state.xp, level: state.level });
    setUpgrades((current) => ({ ...current, [upgrade.id]: nextLevel }));
    dispatch({ type: "BUY_UPGRADE", cost });
  }} onSignOut={signOut}/>;
  if (state.phase === "start") return <StartScreen authReady={authReady && progressReady} currentUser={authUser} onPlayerStart={() => dispatch({ type: "START" })} onGuestStart={async () => {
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
  if (state.phase === "ended") return <main className="animate-screen-in grid min-h-dvh place-items-center bg-[#F8F5F0] px-5 text-center text-[#293A33]"><section className="animate-rise w-full max-w-sm"><p className="text-xs font-bold tracking-[.2em] text-[#789180]">SHIFT COMPLETE</p><h1 className="mt-2 text-4xl font-black">영업 종료</h1><div className="mt-6 grid grid-cols-3 gap-2"><div className="rounded-2xl bg-white p-4"><p className="text-xl font-black">{state.gold}</p><p className="text-[10px] font-bold text-[#7D8982]">GOLD</p></div><div className="rounded-2xl bg-white p-4"><p className="text-xl font-black">{state.xp}</p><p className="text-[10px] font-bold text-[#7D8982]">XP</p></div><div className="rounded-2xl bg-white p-4"><p className="text-xl font-black">{state.level}</p><p className="text-[10px] font-bold text-[#7D8982]">LEVEL</p></div></div>{authUser && !authUser.isAnonymous ? <button className="ui-button mt-7 min-h-14 w-full rounded-2xl bg-[#355E4D] px-8 font-bold text-white" onClick={() => { if (userId) void persistPlayerProgress(userId, { gold: state.gold, xp: state.xp, level: state.level }); dispatch({ type: "RETURN_HOME" }); }} type="button">카페 홈으로</button> : <><p className="mt-5 text-sm leading-6 text-[#6F7B75]">로그인하면 카페 성장과 레시피를 저장하고<br/>계속 성장시킬 수 있어요.</p><button className="ui-button mt-5 min-h-14 w-full rounded-2xl bg-[#355E4D] px-8 font-bold text-white" onClick={() => setLoginOpen(true)} type="button">로그인하고 이어하기</button></>}<button className="ui-button mt-3 min-h-12 w-full rounded-2xl border border-[#D8D8D2] bg-white px-8 font-bold" onClick={() => window.location.reload()} type="button">처음 화면으로</button></section><LoginModal onClose={() => setLoginOpen(false)} open={loginOpen}/></main>;
  const move = (from: Position, to: Position) => { if (processMoveOrMerge(state, from, to, recipes) === state) return false; dispatch({ type: "MOVE_OR_MERGE", from, to, recipes }); return true; };
  const serve = (from: Position, orderId: string) => { const itemId = state.grid[from.y]?.[from.x]?.itemId; const order = state.orders.find((item) => item.id === orderId); if (!itemId || itemId !== order?.itemId) return false; const coffeeBonus = itemId.includes("cafe") ? (upgrades.espresso_speed ?? 0) * 0.04 : 0; const milkBonus = itemId.includes("latte") ? (upgrades.steam_speed ?? 0) * 0.04 : 0; const tipBonus = (upgrades.tip_bonus ?? 0) * 0.05; const bonusGold = Math.round(order.reward * (coffeeBonus + milkBonus + tipBonus)); const bonusTimeSec = (upgrades.guest_patience ?? 0) * 2; dispatch({ type: "SERVE_ORDER", from, orderId, replacement: makeOrder(sequence.current++), bonusGold, bonusTimeSec }); return true; };
  const addItem = () => { if (!state.grid.flat().some((cell) => cell.itemId === null)) return false; const grinderBoost = Math.min(0.5, (upgrades.grinder_speed ?? 0) * 0.1); const itemId = Math.random() < grinderBoost ? "coffee_beans" : baseItems[Math.floor(Math.random() * baseItems.length)] ?? baseItems[0]; dispatch({ type: "ADD_ITEM", itemId }); if (Math.random() < (upgrades.inventory_storage ?? 0) * 0.08) dispatch({ type: "ADD_ITEM", itemId: baseItems[Math.floor(Math.random() * baseItems.length)] ?? baseItems[0] }); return true; };
  return <><MergeBoard currentUser={authUser} itemLabels={labels} onAddItem={addItem} onLoginRequest={() => setLoginOpen(true)} onMove={move} onServe={serve} state={state}/><LoginModal mode={authUser?.isAnonymous ? "link" : "sign-in"} onClose={() => setLoginOpen(false)} open={loginOpen}/></>;
};
