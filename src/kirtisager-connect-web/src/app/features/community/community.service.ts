import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { environment } from '../../../environments/environment';
export const postTypes = [
  { value: 'GeneralDiscussion', label: 'General Discussion' },
  { value: 'AskCommunity', label: 'Ask Community' },
  { value: 'RequestHelp', label: 'Request Help' },
  { value: 'LostItem', label: 'Lost Item' },
  { value: 'FoundItem', label: 'Found Item' },
  { value: 'Suggestion', label: 'Suggestion' },
];
export type PostType =
  'GeneralDiscussion' | 'AskCommunity' | 'RequestHelp' | 'LostItem' | 'FoundItem' | 'Suggestion';
export type PostStatus = 'Active' | 'Resolved' | 'Archived';
export type Contact = 'None' | 'Call' | 'WhatsApp' | 'Both';
export interface PostInput {
  postType: PostType;
  title: string;
  description: string;
  contactPreference: Contact;
  clientRequestId: string;
  concurrencyVersion?: string;
}
export interface Photo {
  id: string;
  displayOrder: number;
  url: string;
}
export interface Post extends Omit<PostInput, 'clientRequestId'> {
  id: string;
  status: PostStatus;
  authorName: string;
  isOwner: boolean;
  contactNumber: string | null;
  createdAt: string;
  updatedAt: string;
  resolvedAt: string | null;
  archivedAt: string | null;
  concurrencyVersion: string;
  likeCount: number;
  likedByMe: boolean;
  commentCount: number;
  images: Photo[];
}
export interface Comment {
  id: string;
  parentCommentId: string | null;
  content: string | null;
  authorName: string | null;
  isOwner: boolean;
  isArchived: boolean;
  createdAt: string;
  updatedAt: string;
  concurrencyVersion: string;
  replyCount: number;
}
export interface Page<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}
export const reportReasons = [
  'Harassment',
  'Threats',
  'Spam',
  'Scam',
  'IllegalContent',
  'Privacy',
  'InappropriateImage',
  'Other',
];
export function typeLabel(type: string) {
  return postTypes.find((t) => t.value === type)?.label ?? type;
}
export function canResolve(post: Post) {
  return ['AskCommunity', 'RequestHelp', 'LostItem', 'FoundItem'].includes(post.postType);
}
export function errorMessage(error: any) {
  return (
    error?.error?.detail ??
    error?.error?.title ??
    error?.error?.message ??
    'Could not connect. Please retry.'
  );
}
export function requestId() {
  return typeof crypto.randomUUID === 'function'
    ? crypto.randomUUID()
    : '10000000-1000-4000-8000-100000000000'.replace(/[018]/g, (c) =>
        (
          Number(c) ^
          (crypto.getRandomValues(new Uint8Array(1))[0] & (15 >> (Number(c) / 4)))
        ).toString(16),
      );
}
@Injectable({ providedIn: 'root' })
export class CommunityService {
  private http = inject(HttpClient);
  private root = environment.apiBaseUrl + '/community/posts';
  browse(filters: Record<string, string | number>, mine = false) {
    let params = new HttpParams();
    for (const [k, v] of Object.entries(filters))
      if (v !== '' && v != null) params = params.set(k, v);
    return this.http.get<Page<Post>>(this.root + (mine ? '/mine' : ''), { params });
  }
  detail(id: string) {
    return this.http.get<Post>(this.root + '/' + id);
  }
  save(input: PostInput, id?: string) {
    return id
      ? this.http.put<Post>(this.root + '/' + id, input)
      : this.http.post<Post>(this.root, input);
  }
  status(p: Post, status: PostStatus) {
    return this.http.patch<Post>(this.root + '/' + p.id + '/status', {
      status,
      concurrencyVersion: p.concurrencyVersion,
    });
  }
  like(p: Post) {
    return p.likedByMe
      ? this.http.delete<{ likeCount: number; likedByMe: boolean }>(
          this.root + '/' + p.id + '/like',
        )
      : this.http.put<{ likeCount: number; likedByMe: boolean }>(
          this.root + '/' + p.id + '/like',
          {},
        );
  }
  comments(id: string, page = 1, parentCommentId?: string) {
    return this.http.get<Page<Comment>>(this.root + '/' + id + '/comments', {
      params: { page, ...(parentCommentId ? { parentCommentId } : {}) },
    });
  }
  comment(id: string, content: string, parentCommentId: string | null, clientRequestId: string) {
    return this.http.post<Comment>(this.root + '/' + id + '/comments', {
      content,
      parentCommentId,
      clientRequestId,
    });
  }
  editComment(id: string, c: Comment, content: string) {
    return this.http.put<Comment>(this.root + '/' + id + '/comments/' + c.id, {
      content,
      concurrencyVersion: c.concurrencyVersion,
    });
  }
  archiveComment(id: string, c: Comment) {
    return this.http.delete<Comment>(this.root + '/' + id + '/comments/' + c.id, {
      headers: { 'If-Match': c.concurrencyVersion },
    });
  }
  upload(p: Post, file: File, clientRequestId: string) {
    const data = new FormData();
    data.append('file', file);
    data.append('concurrencyVersion', p.concurrencyVersion);
    data.append('clientRequestId', clientRequestId);
    return this.http.post<Post>(this.root + '/' + p.id + '/images', data);
  }
  remove(p: Post, id: string) {
    return this.http.delete<Post>(this.root + '/' + p.id + '/images/' + id, {
      headers: { 'If-Match': p.concurrencyVersion },
    });
  }
  reorder(p: Post, imageIds: string[]) {
    return this.http.put<Post>(this.root + '/' + p.id + '/images/order', {
      imageIds,
      concurrencyVersion: p.concurrencyVersion,
    });
  }
  report(id: string, reason: string, description: string, commentId?: string) {
    return this.http.post<{ id: string; message: string }>(
      this.root + '/' + id + (commentId ? '/comments/' + commentId : '') + '/reports',
      { reason, description },
    );
  }
}
