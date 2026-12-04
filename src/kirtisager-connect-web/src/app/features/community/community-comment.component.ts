import { Component, input, output } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { Comment } from './community.service';
@Component({
  selector: 'app-community-comment',
  standalone: true,
  imports: [DatePipe, MatButtonModule],
  template: ` <article class="comment">
    <div class="meta">
      {{ item().isArchived ? 'Removed comment' : item().authorName }} ·
      {{ item().createdAt | date: 'short' }}
      @if (!item().isArchived && item().updatedAt !== item().createdAt) {
        <span> · Edited</span>
      }
    </div>
    <p class="text">{{ item().isArchived ? 'This comment was removed.' : item().content }}</p>
    @if (!item().isArchived) {
      <div class="actions">
        @if (active() && !item().parentCommentId) {
          <button mat-button [disabled]="busy()" (click)="reply.emit(item())">Reply</button>
        }
        @if (item().isOwner) {
          @if (active()) {
            <button mat-button [disabled]="busy()" (click)="edit.emit(item())">Edit</button>
          }
          @if (visible()) {
            <button mat-button [disabled]="busy()" (click)="archive.emit(item())">Remove</button>
          }
        }
        @if (visible()) {
          <button mat-button [disabled]="busy()" (click)="report.emit(item())">Report</button>
        }
      </div>
    }
  </article>`,
  styleUrl: './community.scss',
})
export class CommunityCommentComponent {
  item = input.required<Comment>();
  active = input(false);
  visible = input(true);
  busy = input(false);
  reply = output<Comment>();
  edit = output<Comment>();
  archive = output<Comment>();
  report = output<Comment>();
}
