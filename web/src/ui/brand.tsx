// The logo and the identity's symbols, always from the brand files: never retyped or recoloured.
import { useTheme } from "@/app/theme";
import { useI18n } from "@/i18n/I18nProvider";
import logoArabic from "@brand/logos/wasla-logo-arabic.svg";
import logoArabicDark from "@brand/logos/wasla-logo-arabic-on-dark.svg";
import logoLatin from "@brand/logos/wasla-logo-latin.svg";
import logoLatinDark from "@brand/logos/wasla-logo-latin-on-dark.svg";
import pin from "@brand/symbols/pin.svg";
import pinDark from "@brand/symbols/pin-on-dark.svg";
import deadline from "@brand/symbols/deadline.svg";
import deadlineDark from "@brand/symbols/deadline-on-dark.svg";
import community from "@brand/symbols/community.svg";
import communityDark from "@brand/symbols/community-on-dark.svg";

/** Arabic lockup on Arabic screens, Latin on English ones; the -on-dark file in the dark theme. */
export function Logo({ size = "md" }: { size?: "md" | "lg" }) {
  const { lang, t } = useI18n();
  const { theme } = useTheme();
  const dark = theme === "dark";
  const src = lang === "ar" ? (dark ? logoArabicDark : logoArabic) : dark ? logoLatinDark : logoLatin;
  return <img className={`logo${size === "lg" ? " logo--lg" : ""}`} src={src} alt={t.meta.name} />;
}

const SYMBOLS = {
  pin: [pin, pinDark],
  deadline: [deadline, deadlineDark],
  community: [community, communityDark],
} as const;

export type SymbolName = keyof typeof SYMBOLS;

/** Places use `pin`, expiry dates `deadline`, donors and volunteers `community`. Decorative: the word next to it carries the meaning. */
export function BrandSymbol({ name, size = 24 }: { name: SymbolName; size?: 24 | 32 | 48 }) {
  const { theme } = useTheme();
  return <img className="symbol" src={SYMBOLS[name][theme === "dark" ? 1 : 0]} width={size} height={size} alt="" />;
}
