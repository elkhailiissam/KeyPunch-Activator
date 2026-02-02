import express, { type Request, Response } from "express";
import { createServer } from "http";
import { registerRoutes } from "./Routes/Routes";
import { serveStatic } from "./Services/StaticService";
import { requestLogger } from "./Middleware/RequestLogger";
import { errorHandler, AppError } from "./Utilities/ErrorHandler";
import { logger } from "./Utilities/Logger";

const app = express();
const httpServer = createServer(app);

declare module "http" {
  interface IncomingMessage {
    rawBody: unknown;
  }
}

app.use(
  express.json({
    verify: (req, _res, buf) => {
      req.rawBody = buf;
    },
  })
);

app.use(express.urlencoded({ extended: false }));
app.use(requestLogger);

(async () => {
  try {
    await registerRoutes(httpServer, app);

    app.use((_req: Request, res: Response) => {
      throw new AppError(404, "Route not found");
    });

    app.use(errorHandler);

    if (process.env.NODE_ENV === "production") {
      serveStatic(app);
    } else {
      const { setupVite } = await import("./Services/ViteService");
      await setupVite(httpServer, app);
    }

    const port = parseInt(process.env.PORT || "5000", 10);
    httpServer.listen(
      {
        port,
        host: "0.0.0.0",
        reusePort: true,
      },
      () => {
        logger.info("Server", `Serving on port ${port}`);
      }
    );
  } catch (error) {
    logger.error("Server", `Failed to start server: ${error instanceof Error ? error.message : String(error)}`);
    process.exit(1);
  }
})();
