import type { GameState, ItemId, Order, Position, Recipe } from "../types/game";
import { processMoveOrMerge } from "./mergeEngine";

export type GameAction =
  | Readonly<{ type: "START" }>
  | Readonly<{ type: "TICK" }>
  | Readonly<{ type: "MOVE_OR_MERGE"; from: Position; to: Position; recipes: readonly Recipe[] }>
  | Readonly<{ type: "ADD_ITEM"; itemId: ItemId }>
  | Readonly<{ type: "SERVE_ORDER"; from: Position; orderId: string; replacement: Order }>;

const updateCell = (
  state: GameState,
  position: Position,
  itemId: ItemId | null,
) => state.grid.map((row, y) => row.map((cell, x) =>
  x === position.x && y === position.y ? { ...cell, itemId } : cell,
));

export const addItemToBoard = (state: GameState, itemId: ItemId): GameState => {
  const empty = state.grid.flat().find((cell) => cell.itemId === null);
  return empty ? { ...state, grid: updateCell(state, empty, itemId) } : state;
};

export const serveOrder = (
  state: GameState,
  from: Position,
  orderId: string,
  replacement: Order,
): GameState => {
  const itemId = state.grid[from.y]?.[from.x]?.itemId;
  const order = state.orders.find((candidate) => candidate.id === orderId);
  if (!itemId || !order || itemId !== order.itemId) return state;

  return {
    ...state,
    gold: state.gold + order.reward,
    grid: updateCell(state, from, null),
    orders: state.orders.map((candidate) =>
      candidate.id === orderId ? replacement : candidate,
    ),
  };
};

export const gameReducer = (state: GameState, action: GameAction): GameState => {
  if (action.type === "START") {
    return { ...state, phase: "playing", remainingTimeSec: 300 };
  }
  if (state.phase !== "playing") return state;

  if (action.type === "TICK") {
    const remainingTimeSec = Math.max(0, state.remainingTimeSec - 1);
    return {
      ...state,
      remainingTimeSec,
      phase: remainingTimeSec === 0 ? "ended" : "playing",
    };
  }
  if (action.type === "MOVE_OR_MERGE") {
    return processMoveOrMerge(state, action.from, action.to, action.recipes);
  }
  if (action.type === "ADD_ITEM") return addItemToBoard(state, action.itemId);
  if (action.type === "SERVE_ORDER") {
    return serveOrder(state, action.from, action.orderId, action.replacement);
  }
  return state;
};
