import { Button, CommentItem, Composer, State } from '@/shared/ui';
import { useState } from "react";
import { getLocalDateTime } from "@/shared/lib/date";
import { getComments } from "@/shared/api/generated/comments/comments";
import defaultProfilePic from "@/shared/assets/defaultProfilePic.png";

const commentsApi = getComments();

const Comment = ({ comment, postId }) => {
    const [showReply, setShowReply] = useState(false);
    const [children, setChildren] = useState(comment.children ?? []);

    const reply = async (text) => {
        const response = await commentsApi.postApiCommentsCreate({
            postId,
            replyTo: comment.id,
            text,
        });
        if (response.status !== 200) throw new Error('Не удалось отправить ответ');
        setChildren(previous => [...previous, response.data]);
        setShowReply(false);
    };

    return (
        <CommentItem
            name={comment.username}
            avatar={comment.userAvatar || defaultProfilePic}
            time={getLocalDateTime(comment.createdAt)}
            actions={showReply ? (
                <Composer placeholder="Текст ответа" onSend={reply} onCancel={() => setShowReply(false)} />
            ) : (
                <Button type="button" size="small" variant="ghost" onClick={() => setShowReply(true)}>Ответить</Button>
            )}
            replies={children.length > 0 && children.map(child => (
                <Comment key={child.id} comment={child} postId={postId} />
            ))}
        >
            {comment.text}
        </CommentItem>
    );
};

// Компонент списка комментариев
const CommentsList = ({ comments, postId }) => {
    return (
        <div className="comments-list">
            {comments.length > 0 ? (
                comments.map(comment => (
                    <Comment key={comment.id} comment={comment} postId={postId} />
                ))
            ) : (
                <State>Пока нет комментариев. Будьте первым!</State>
            )}
        </div>
    );
};

export default CommentsList;
