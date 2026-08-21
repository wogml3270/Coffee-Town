import type { ItemId } from "../types/game";

type GameIconProps = Readonly<{ itemId: ItemId; className?: string }>;

const common = { viewBox: "0 0 64 64", fill: "none", xmlns: "http://www.w3.org/2000/svg" };

export const GameIcon = ({ itemId, className = "size-10" }: GameIconProps) => {
  if (itemId.includes("bean")) return (
    <svg {...common} className={className} aria-hidden="true"><path d="M46 10C26 8 11 23 14 43c2 13 15 16 25 8 13-10 18-28 7-41Z" fill="#9B6B57"/><path d="M43 14c-2 13-10 18-25 30" stroke="#5F3E34" strokeWidth="5" strokeLinecap="round"/></svg>
  );
  if (itemId.includes("milk")) return (
    <svg {...common} className={className} aria-hidden="true"><path d="M20 16h26l5 10v30H14V26l6-10Z" fill="#F8FBFF" stroke="#6E8DA1" strokeWidth="3"/><path d="M20 16V8h25v8M15 29h36v18H15z" fill="#CDEBF4"/><path d="M25 38h16" stroke="#4C8DA8" strokeWidth="4" strokeLinecap="round"/></svg>
  );
  if (itemId.includes("lemon")) return (
    <svg {...common} className={className} aria-hidden="true"><circle cx="32" cy="33" r="22" fill="#F4D77A" stroke="#C99E2E" strokeWidth="3"/><path d="m32 33 13-16M32 33l-19 2M32 33l11 17" stroke="#FFF4B7" strokeWidth="3"/></svg>
  );
  if (itemId.includes("grapefruit")) return (
    <svg {...common} className={className} aria-hidden="true"><circle cx="32" cy="33" r="22" fill="#F2A197" stroke="#C96662" strokeWidth="3"/><path d="m32 33 13-16M32 33l-19 2M32 33l11 17" stroke="#FFD1C9" strokeWidth="3"/></svg>
  );
  if (itemId.includes("matcha")) return (
    <svg {...common} className={className} aria-hidden="true"><path d="M12 48C14 25 27 13 53 12c-1 24-15 38-41 36Z" fill="#88B58A" stroke="#4F7C59" strokeWidth="3"/><path d="M17 44c10-10 19-17 30-25" stroke="#E4F1D8" strokeWidth="3" strokeLinecap="round"/></svg>
  );
  if (itemId.includes("latte")) return (
    <svg {...common} className={className} aria-hidden="true"><path d="M13 19h39l-4 33H18l-5-33Z" fill="#F4E8D5" stroke="#76594C" strokeWidth="3"/><ellipse cx="32.5" cy="19" rx="19.5" ry="8" fill="#D9B798" stroke="#76594C" strokeWidth="3"/><path d="M24 18c5-5 12-5 17 0-5 5-12 5-17 0Z" fill="#FFF8E9"/></svg>
  );
  return (
    <svg {...common} className={className} aria-hidden="true"><path d="M13 18h36v23c0 10-8 16-18 16S13 51 13 41V18Z" fill="#A46D54" stroke="#5B4037" strokeWidth="3"/><path d="M49 25h5c8 0 8 14 0 14h-5" stroke="#5B4037" strokeWidth="4"/><ellipse cx="31" cy="18" rx="18" ry="7" fill="#6D4536"/></svg>
  );
};

