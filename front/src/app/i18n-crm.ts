import i18n from './i18n'

const ru = { commandPalette: 'Поиск раздела (Ctrl+K)', crm: 'CRM', leads: 'Лиды', risk: 'Риски и долги', leadNew: 'Новые', leadContacted: 'Контакт', leadTrial: 'Пробное занятие', leadWon: 'Конвертированы', leadLost: 'Потеряны', convert: 'Конвертировать в студента', lostReason: 'Причина отказа', atRisk: 'Студенты в зоне риска', debtors: 'Должники', debt: 'Долг', riskScore: 'Риск', student: 'Студент', factors: 'Факторы', retry: 'Повторить' }
const en = { commandPalette: 'Jump to… (Ctrl+K)', crm: 'CRM', leads: 'Leads', risk: 'Risk & debts', leadNew: 'New', leadContacted: 'Contacted', leadTrial: 'Trial scheduled', leadWon: 'Converted', leadLost: 'Lost', convert: 'Convert to student', lostReason: 'Lost reason', atRisk: 'At-risk students', debtors: 'Debtors', debt: 'Debt', riskScore: 'Risk', student: 'Student', factors: 'Factors', retry: 'Retry' }
const tg = { commandPalette: 'Ҷустуҷӯи бахш (Ctrl+K)', crm: 'CRM', leads: 'Лидҳо', risk: 'Хатар ва қарзҳо', leadNew: 'Нав', leadContacted: 'Тамос', leadTrial: 'Дарси озмоишӣ', leadWon: 'Табдил ёфт', leadLost: 'Аз даст рафт', convert: 'Табдил ба донишҷӯ', lostReason: 'Сабаби радкунӣ', atRisk: 'Донишҷӯёни дар хатар', debtors: 'Қарздорон', debt: 'Қарз', riskScore: 'Хатар', student: 'Донишҷӯ', factors: 'Омилҳо', retry: 'Такрор' }

i18n.addResourceBundle('ru', 'translation', ru, true)
i18n.addResourceBundle('en', 'translation', en, true)
i18n.addResourceBundle('tg', 'translation', tg, true)
