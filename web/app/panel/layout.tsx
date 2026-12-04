import type { Metadata } from "next";

// El panel es de uso interno: que no lo indexen los buscadores. Tampoco se enlaza desde la
// navegación pública.
export const metadata: Metadata = {
  robots: { index: false, follow: false },
};

export default function PanelLayout({ children }: LayoutProps<"/panel">) {
  return children;
}
