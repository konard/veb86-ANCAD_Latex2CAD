;;; Run L2CCHECK after inserting the unmodified example at height 3.5.
;;; Select an Arial or other Unicode TrueType style before inserting.
(defun c:L2CCHECK (/ selection reference definition entity data kind glyphs rules
                     extra sigma sigma-height style-mismatch style layer)
  (if (setq selection (entsel "\nSelect the inserted example formula: "))
    (progn
      (setq reference (entget (car selection))
            layer (getvar "CLAYER")
            style (getvar "TEXTSTYLE")
            glyphs 0 rules 0 extra 0)
      (if (and (= (cdr (assoc 0 reference)) "INSERT")
               (setq definition (tblsearch "BLOCK" (cdr (assoc 2 reference)))))
        (progn
          (setq entity (cdr (assoc -2 definition)))
          (while (and entity
                      (setq data (entget entity))
                      (/= (setq kind (cdr (assoc 0 data))) "ENDBLK"))
            (cond
              ((= kind "TEXT")
               (setq glyphs (1+ glyphs))
               (if (/= (strcase (cdr (assoc 7 data))) (strcase style))
                 (setq style-mismatch T))
               (if (= (cdr (assoc 1 data)) "σ")
                 (setq sigma T sigma-height (cdr (assoc 40 data)))))
              ((= kind "LINE") (setq rules (1+ rules)))
              (T (setq extra (1+ extra))))
            (setq entity (entnext entity)))
          (if (and (= glyphs 13) (= rules 2) (= extra 0) sigma
                   (equal sigma-height 3.5 1e-8) (not style-mismatch)
                   (= (strcase (cdr (assoc 8 reference))) (strcase layer))
                   (equal (cdr (assoc 41 reference)) 1.0 1e-8)
                   (equal (cdr (assoc 42 reference)) 1.0 1e-8)
                   (equal (cdr (assoc 43 reference)) 1.0 1e-8))
            (princ "\nPASS: 13 text entities, 2 lines, Unicode sigma, current style and layer, scale 1:1.")
            (princ
              (strcat "\nFAIL: text=" (itoa glyphs) ", lines=" (itoa rules)
                      ", other=" (itoa extra) ". Check the height, style, layer and scale."))))
        (princ "\nFAIL: the selected object is not a block reference."))))
  (princ))
