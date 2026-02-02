export function sanitizeErrorMessage(error: unknown): string {
  if (error instanceof Error) {
    const message = error.message;
    
    if (process.env.NODE_ENV === "production") {
      if (message.includes("Failed to fetch") || message.includes("NetworkError")) {
        return "Network error. Please check your connection.";
      }
      if (message.includes("401") || message.includes("Unauthorized")) {
        return "Authentication required. Please log in.";
      }
      if (message.includes("403") || message.includes("Forbidden")) {
        return "Access denied. You don't have permission.";
      }
      if (message.includes("404") || message.includes("Not Found")) {
        return "Resource not found.";
      }
      if (message.includes("500") || message.includes("Internal Server Error")) {
        return "Server error. Please try again later.";
      }
      return "An unexpected error occurred. Please try again.";
    }
    
    return message;
  }
  
  return "An unexpected error occurred. Please try again.";
}

export function isNetworkError(error: unknown): boolean {
  if (error instanceof Error) {
    return (
      error.message.includes("Failed to fetch") ||
      error.message.includes("NetworkError") ||
      error.message.includes("Network request failed")
    );
  }
  return false;
}

