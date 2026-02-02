type LogLevel = "info" | "warn" | "error" | "debug";

class Logger {
  private formatTime(): string {
    return new Date().toLocaleTimeString("en-US", {
      hour: "numeric",
      minute: "2-digit",
      second: "2-digit",
      hour12: true,
    });
  }

  private formatLog(level: LogLevel, source: string, message: string): string {
    const timestamp = this.formatTime();
    return `${timestamp} [${level.toUpperCase()}] [${source}] ${message}`;
  }

  private log(level: LogLevel, source: string, message: string): void {
    const formatted = this.formatLog(level, source, message);
    
    switch (level) {
      case "error":
        console.error(formatted);
        break;
      case "warn":
        console.warn(formatted);
        break;
      case "debug":
        if (process.env.NODE_ENV === "development") {
          console.debug(formatted);
        }
        break;
      default:
        console.log(formatted);
    }
  }

  info(source: string, message: string): void {
    this.log("info", source, message);
  }

  warn(source: string, message: string): void {
    this.log("warn", source, message);
  }

  error(source: string, message: string): void {
    this.log("error", source, message);
  }

  debug(source: string, message: string): void {
    this.log("debug", source, message);
  }
}

export const logger = new Logger();

