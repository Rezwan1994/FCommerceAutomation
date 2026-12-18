import { Injectable, inject, signal } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { ConversationListItem, MessageDto } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class InboxHubService {
  private readonly auth = inject(AuthService);
  private connection: signalR.HubConnection | null = null;

  readonly connected = signal(false);
  readonly messageReceived$ = new Subject<{ message: MessageDto; conversation: ConversationListItem }>();
  readonly messageSent$ = new Subject<{ message: MessageDto; conversation: ConversationListItem }>();
  readonly conversationUpdated$ = new Subject<ConversationListItem>();
  readonly aiStatusChanged$ = new Subject<{ conversationId: string; handlingMode: string }>();

  async connect(): Promise<void> {
    if (this.connection && this.connection.state === signalR.HubConnectionState.Connected) return;
    const token = this.auth.accessToken;
    if (!token) return;

    this.connection = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/inbox', { accessTokenFactory: () => this.auth.accessToken ?? '' })
      .withAutomaticReconnect()
      .build();

    this.connection.on('message.received', (payload) => this.messageReceived$.next(payload));
    this.connection.on('message.sent', (payload) => this.messageSent$.next(payload));
    this.connection.on('conversation.updated', (payload) => this.conversationUpdated$.next(payload));
    this.connection.on('ai.status.changed', (payload) => this.aiStatusChanged$.next(payload));
    this.connection.onclose(() => this.connected.set(false));
    this.connection.onreconnected(() => this.connected.set(true));

    try {
      await this.connection.start();
      this.connected.set(true);
    } catch {
      this.connected.set(false);
    }
  }

  async disconnect(): Promise<void> {
    if (this.connection) {
      await this.connection.stop();
      this.connection = null;
      this.connected.set(false);
    }
  }
}
