import React from 'react';
import { reportClientError } from '../lib/clientLog';

interface Props {
  children: React.ReactNode;
  fallback: React.ReactNode;
  onError?: (err: Error) => void;
}

interface State {
  hasError: boolean;
}

export class ErrorBoundary extends React.Component<Props, State> {
  state: State = { hasError: false };

  static getDerivedStateFromError(): State {
    return { hasError: true };
  }

  componentDidCatch(error: Error, info: React.ErrorInfo) {
    // V02: gửi log về /api/v1/client-logs trước khi gọi callback cũ.
    reportClientError({
      message: error.message,
      stack: error.stack,
      level: 'error',
    });
    this.props.onError?.(error);
    if (typeof console !== 'undefined') console.error('ErrorBoundary caught:', error, info);
  }

  render() {
    if (this.state.hasError) return this.props.fallback;
    return this.props.children;
  }
}
