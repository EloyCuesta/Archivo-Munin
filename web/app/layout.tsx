import type { Metadata } from "next";
import "./globals.css";

export const metadata: Metadata = {
  title: "Archivo Munin",
  description: "Transparencia política: declaraciones, votos y datos económicos con su fuente.",
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="es">
      <body>{children}</body>
    </html>
  );
}
