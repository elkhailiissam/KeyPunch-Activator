import type { Request, Response, NextFunction } from "express";
import { logger } from "./Logger";

export class AppError extends Error {
  constructor(
    public statusCode: number,
    message: string,
    public isOperational = true
  ) {
    super(message);
    this.name = this.constructor.name;
    Error.captureStackTrace(this, this.constructor);
  }
}

export function sanitizeErrorMessage(error: unknown): string {
  if (error instanceof AppError) {
    return error.message;
  }

  if (error instanceof Error) {
    if (process.env.NODE_ENV === "production") {
      return "An unexpected error occurred";
    }
    return error.message;
  }

  return "An unexpected error occurred";
}

export function errorHandler(
  err: unknown,
  req: Request,
  res: Response,
  _next: NextFunction
): void {
  const statusCode = err instanceof AppError ? err.statusCode : 500;
  const message = sanitizeErrorMessage(err);

  if (!(err instanceof AppError && err.isOperational)) {
    logger.error("ErrorHandler", `Unhandled error: ${err instanceof Error ? err.message : String(err)}`);
    
    if (err instanceof Error && err.stack) {
      logger.debug("ErrorHandler", err.stack);
    }
  }

  res.status(statusCode).json({ message });
}

