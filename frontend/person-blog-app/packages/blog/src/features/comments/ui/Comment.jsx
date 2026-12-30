import { Button, Input } from '@/shared/ui';
import { useState } from "react";
import { getLocalDateTime } from "@/shared/lib/date";
import { getComments } from "@/shared/api/generated/comments/comments";
import defaultProfilePic from "@/shared/assets/defaultProfilePic.png";

const commentsApi = getComments();

const Comment = ({ comment, postId, depth }) => {
    const [newCommentText, setNewCommentText] = useState('')
    const [showReply, setShowReply] = useState(false);
    const [children, setChildren] = useState(comment.children ?? [])
    const handleAddComment = async (replyId) => {
        if (!newCommentText.trim() || !postId) return;
        try {
            const response = await commentsApi.postApiCommentsCreate({
                postId: postId,
                replyTo: replyId,
                text: newCommentText
            });

            if (response.status === 200) {
                setNewCommentText('');
                setChildren(prev => [...prev, response.data])
                setShowReply(false);
            }
        } catch (error) {
            console.error("Ошибка при добавлении комментария:", error);
        }
    };

    return (
        <div className='comment'>
            <img
                src={comment.userAvatar || defaultProfilePic}
                className="comment-avatar"
                alt="Аватар пользователя"
            />

            <div className="comment-content">
                <div className="comment-header">
                    <div className="comment-author">{comment.username}</div>
                    <div className="comment-date">{getLocalDateTime(comment.createdAt)}</div>
                </div>

                <div className="comment-text">{comment.text}</div>

                <div className="comment-actions">
                    {!showReply &&
                        <Button type="button" size="small" onClick={() => setShowReply(true)}>
                            Ответить
                        </Button>
                    }
                    {showReply &&
                        <div className="comment-input-container">
                            <Input aria-label="Текст ответа"
                                type="text"
                                value={newCommentText}
                                onChange={(e) => setNewCommentText(e.target.value)}
                                placeholder="Добавьте комментарий..."
                                className="comment-input"
                            />
                            <Button
                                onClick={() => handleAddComment(comment.id)}
                                type="button" size="small"
                                disabled={!newCommentText.trim()}>
                                Отправить
                            </Button>
                            <Button
                                onClick={() => { setShowReply(false); setNewCommentText('') }}
                                type="button" variant="secondary" size="small"
                            >
                                Отмена
                            </Button>
                        </div>
                    }
                </div>

                {children && (
                    <div className="comment-replies">
                        {children.map(childComment => (
                            <Comment
                                key={childComment.id}
                                comment={childComment}
                                postId={postId}
                                depth={depth + 1}
                            />
                        ))}
                    </div>
                )}
            </div>
        </div>
    );
};

// Компонент списка комментариев
const CommentsList = ({ comments, postId }) => {
    return (
        <div className="comments-list">
            {comments.length > 0 ? (
                comments.map(comment => (
                    <Comment key={comment.id} comment={comment} postId={postId} depth={0} />
                ))
            ) : (
                <div className="no-comments">Пока нет комментариев. Будьте первым!</div>
            )}
        </div>
    );
};

export default CommentsList;
