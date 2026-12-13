import path from "node:path";
import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  // Los metadatos de los documentos institucionales están en datos/, junto a web/.
  turbopack: { root: path.join(__dirname, "..") },
  cacheComponents: true,
  partialPrefetching: true,
};

export default nextConfig;
