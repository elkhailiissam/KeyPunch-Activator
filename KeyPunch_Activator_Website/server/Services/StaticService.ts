import express, { type Express } from "express";
import fs from "fs";
import path from "path";
import { logger } from "../Utilities/Logger";

export function serveStatic(app: Express): void {
  const distPath = path.resolve(__dirname, "public");
  
  if (!fs.existsSync(distPath)) {
    logger.error("StaticService", `Build directory not found: ${distPath}`);
    throw new Error(
      `Build directory not found: ${distPath}. Build the client first.`
    );
  }

  app.use(express.static(distPath));

  app.use("*", (_req, res) => {
    res.sendFile(path.resolve(distPath, "index.html"));
  });
}

