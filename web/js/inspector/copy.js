// @ts-check
import { t } from '../core/i18n.js';

/** @param {string} key */
export const label = (key) => t(`security.inspectorCopy.ui.${key}`);
/** @param {string} key */
export const technical = (key) => t(`security.inspectorCopy.technical.${key}`);
/** @param {import('./events.js').Example} key */
export const cardTitle = (key) => t(`security.inspectorCopy.cards.${key}.title`);
/** @param {import('./events.js').Example} key */
export const cardText = (key) => t(`security.inspectorCopy.cards.${key}.body`);
/** @param {import('./events.js').Lesson} lesson */
export const instructorNote = (lesson) => t(`security.inspectorCopy.notes.${lesson}`);
